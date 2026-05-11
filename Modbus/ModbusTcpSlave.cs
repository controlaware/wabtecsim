using System.Net;
using System.Net.Sockets;
using Wabtec16V250Sim.Models;
using Wabtec16V250Sim.Simulation;

namespace Wabtec16V250Sim.Modbus;

/// <summary>
/// Minimal Modbus TCP slave.
/// Supports:
///   FC01 - Read Coils            (mapped from register bit 0)
///   FC02 - Read Discrete Inputs  (same mapping)
///   FC03 - Read Holding Registers
///   FC04 - Read Input Registers  (same as holding)
///   FC06 - Write Single Register
///   FC16 - Write Multiple Registers
///
/// MBAP header: Transaction ID (2) | Protocol ID (2) | Length (2) | Unit ID (1)
/// Each engine runs its own listener on a dedicated port.
/// </summary>
public sealed class ModbusTcpSlave : IDisposable
{
    private readonly EngineSimulator _engine;
    private readonly int             _port;
    private readonly byte            _unitId;
    private readonly ILogger         _logger;

    private TcpListener?         _listener;
    private CancellationTokenSource _cts = new();
    private bool _disposed;

    public int Port => _port;

    public ModbusTcpSlave(EngineSimulator engine, int port, byte unitId, ILogger logger)
    {
        _engine = engine;
        _port   = port;
        _unitId = unitId;
        _logger = logger;
    }

    public void Start()
    {
        _listener = new TcpListener(IPAddress.Any, _port);
        _listener.Start();
        _logger.LogInformation("[Modbus] Engine {Id} ({Name}) listening on TCP port {Port} unit={Unit}",
            _engine.EngineId, _engine.EngineName, _port, _unitId);
        _ = AcceptLoopAsync(_cts.Token);
    }

    private async Task AcceptLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                var client = await _listener!.AcceptTcpClientAsync(ct);
                client.NoDelay = true;
                _ = HandleClientAsync(client, ct);
            }
            catch (OperationCanceledException) { break; }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                _logger.LogWarning("[Modbus] Accept error on port {Port}: {Msg}", _port, ex.Message);
                await Task.Delay(500, ct);
            }
        }
    }

    private async Task HandleClientAsync(TcpClient client, CancellationToken ct)
    {
        var ep = client.Client.RemoteEndPoint;
        _logger.LogInformation("[Modbus] Client connected: {EP} → port {Port}", ep, _port);

        using (client)
        {
            await using var stream = client.GetStream();
            var buf = new byte[256];
            try
            {
                while (!ct.IsCancellationRequested)
                {
                    if (!await ReadExactAsync(stream, buf, 0, 6, ct)) break;

                    ushort transId = BE16(buf, 0);
                    ushort protoId = BE16(buf, 2);
                    ushort length  = BE16(buf, 4);

                    if (protoId != 0 || length < 2 || length > 250)
                    {
                        _logger.LogWarning("[Modbus] Invalid MBAP from {EP}", ep);
                        break;
                    }

                    if (!await ReadExactAsync(stream, buf, 6, length, ct)) break;

                    byte unitId = buf[6];
                    byte fc     = buf[7];

                    byte[] response = BuildResponse(transId, unitId, fc, buf, 8, length - 2);
                    await stream.WriteAsync(response, ct);
                }
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                _logger.LogDebug("[Modbus] Client {EP} disconnected: {Msg}", ep, ex.Message);
            }
        }

        _logger.LogInformation("[Modbus] Client disconnected: {EP}", ep);
    }

    private byte[] BuildResponse(ushort transId, byte unitId, byte fc, byte[] req, int pduStart, int pduLen)
    {
        try
        {
            return fc switch
            {
                0x01 or 0x02 => ResReadCoils(transId, unitId, fc, req, pduStart),
                0x03 or 0x04 => ResReadRegs(transId,  unitId, fc, req, pduStart),
                0x06         => ResWriteReg(transId,  unitId, req, pduStart),
                0x10         => ResWriteMultiRegs(transId, unitId, req, pduStart),
                _            => ExceptionResponse(transId, unitId, fc, 0x01), // illegal function
            };
        }
        catch
        {
            return ExceptionResponse(transId, unitId, fc, 0x04); // device failure
        }
    }

    // FC03 / FC04 — Read Holding / Input Registers
    private byte[] ResReadRegs(ushort transId, byte unitId, byte fc, byte[] req, int off)
    {
        ushort startAddr = BE16(req, off);
        ushort count     = BE16(req, off + 2);

        if (count < 1 || count > 125)
            return ExceptionResponse(transId, unitId, fc, 0x03);

        if (startAddr + count > ModbusRegs.RegisterCount)
            return ExceptionResponse(transId, unitId, fc, 0x02); // illegal address

        var regs = _engine.GetRegisters();
        var data = new byte[2 + count * 2];
        data[0] = fc;
        data[1] = (byte)(count * 2);
        for (int i = 0; i < count; i++)
        {
            ushort v = regs[startAddr + i];
            data[2 + i * 2]     = (byte)(v >> 8);
            data[2 + i * 2 + 1] = (byte)(v & 0xFF);
        }
        return WrapMBAP(transId, unitId, data);
    }

    // FC01 / FC02 — Read Coils / Discrete Inputs (bit 0 of each register)
    private byte[] ResReadCoils(ushort transId, byte unitId, byte fc, byte[] req, int off)
    {
        ushort startAddr = BE16(req, off);
        ushort count     = BE16(req, off + 2);

        if (count < 1 || count > 2000)
            return ExceptionResponse(transId, unitId, fc, 0x03);
        if (startAddr + count > ModbusRegs.RegisterCount)
            return ExceptionResponse(transId, unitId, fc, 0x02);

        var regs  = _engine.GetRegisters();
        int byteCount = (count + 7) / 8;
        var data  = new byte[2 + byteCount];
        data[0] = fc;
        data[1] = (byte)byteCount;
        for (int i = 0; i < count; i++)
        {
            if ((regs[startAddr + i] & 1) != 0)
                data[2 + i / 8] |= (byte)(1 << (i % 8));
        }
        return WrapMBAP(transId, unitId, data);
    }

    // FC06 — Write Single Register
    private byte[] ResWriteReg(ushort transId, byte unitId, byte[] req, int off)
    {
        ushort addr  = BE16(req, off);
        ushort value = BE16(req, off + 2);

        if (addr >= ModbusRegs.RegisterCount)
            return ExceptionResponse(transId, unitId, 0x06, 0x02);

        _engine.WriteRegister(addr, value);

        // Echo back (addr + value)
        var data = new byte[] { 0x06,
            (byte)(addr  >> 8), (byte)(addr  & 0xFF),
            (byte)(value >> 8), (byte)(value & 0xFF) };
        return WrapMBAP(transId, unitId, data);
    }

    // FC16 — Write Multiple Registers
    private byte[] ResWriteMultiRegs(ushort transId, byte unitId, byte[] req, int off)
    {
        ushort startAddr = BE16(req, off);
        ushort count     = BE16(req, off + 2);
        byte   byteCount = req[off + 4];

        if (count < 1 || count > 123 || byteCount != count * 2)
            return ExceptionResponse(transId, unitId, 0x10, 0x03);
        if (startAddr + count > ModbusRegs.RegisterCount)
            return ExceptionResponse(transId, unitId, 0x10, 0x02);

        for (int i = 0; i < count; i++)
        {
            ushort v = BE16(req, off + 5 + i * 2);
            _engine.WriteRegister(startAddr + i, v);
        }

        var data = new byte[] { 0x10,
            (byte)(startAddr >> 8), (byte)(startAddr & 0xFF),
            (byte)(count     >> 8), (byte)(count     & 0xFF) };
        return WrapMBAP(transId, unitId, data);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────
    private static byte[] WrapMBAP(ushort transId, byte unitId, byte[] pdu)
    {
        // MBAP: TransId(2) + ProtoId(2) + Length(2) + UnitId(1) + PDU
        int totalLen = 1 + pdu.Length; // unit id + pdu
        var buf = new byte[6 + totalLen];
        buf[0] = (byte)(transId >> 8); buf[1] = (byte)(transId & 0xFF);
        buf[2] = 0; buf[3] = 0;  // protocol id = 0
        buf[4] = (byte)(totalLen >> 8); buf[5] = (byte)(totalLen & 0xFF);
        buf[6] = unitId;
        pdu.CopyTo(buf, 7);
        return buf;
    }

    private static byte[] ExceptionResponse(ushort transId, byte unitId, byte fc, byte exCode)
    {
        var data = new byte[] { (byte)(fc | 0x80), exCode };
        return WrapMBAP(transId, unitId, data);
    }

    private static ushort BE16(byte[] buf, int offset)
        => (ushort)((buf[offset] << 8) | buf[offset + 1]);

    private static async Task<bool> ReadExactAsync(
        NetworkStream stream, byte[] buf, int offset, int count, CancellationToken ct)
    {
        int read = 0;
        while (read < count)
        {
            int n = await stream.ReadAsync(buf, offset + read, count - read, ct);
            if (n == 0) return false;
            read += n;
        }
        return true;
    }

    // ── Dispose ───────────────────────────────────────────────────────────────
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _cts.Cancel();
        _listener?.Stop();
    }
}
