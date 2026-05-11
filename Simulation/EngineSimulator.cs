using Wabtec16V250Sim.Models;
using System.Collections.Concurrent;

namespace Wabtec16V250Sim.Simulation;

/// <summary>
/// Physics simulation of a Wabtec 16V250 diesel engine.
/// Tick rate: 250 ms.  Thread-safe: all state mutations are under _lock.
/// </summary>
public sealed class EngineSimulator : IDisposable
{
    // ── Constants ─────────────────────────────────────────────────────────────
    private const double DT               = 0.25;   // seconds per tick
    private const double RatedPowerKw     = 4500.0;
    private const double IdleRpm          = 900.0;
    private const double FullLoadRpm      = 1050.0;
    private const double MaxRpm           = 1200.0;
    private const double OverspeedTrip    = 1100.0;
    private const double CrankTargetRpm   = 450.0;
    private const double CrankDuration    = 4.0;    // seconds
    private const double StabilizeHold    = 3.0;    // seconds post-ignition
    private const double OilPressTrip     = 200.0;  // kPa
    private const double CoolantTempTrip  = 108.0;  // °C
    private const double EgtWarnTemp      = 620.0;  // °C
    private const double OilTempWarn      = 110.0;  // °C

    // ── Identity ──────────────────────────────────────────────────────────────
    public int    EngineId   { get; }
    public string EngineName { get; }
    public int    ModbusPort { get; }

    // ── Events ────────────────────────────────────────────────────────────────
    public event Action<EngineSnapshot>? OnTick;

    // ── Private mutable state (always access under _lock) ─────────────────────
    private readonly object _lock = new();
    private readonly Random _rng  = new();

    private EngineStatus     _status          = EngineStatus.Stopped;
    private double           _rpm             = 0;
    private double           _targetRpm       = IdleRpm;
    private double           _kw              = 0;
    private double           _torqueKnm       = 0;
    private double           _egt             = 20;
    private double           _cwt             = 20;
    private double           _oilT            = 20;
    private double           _oilP            = 0;
    private double           _boostP          = 0;
    private double           _fuelFlow        = 0;
    private double           _vbat            = 24.0;
    private double           _altV            = 0;
    private double           _runHours        = 1247.3;
    private int              _loadPct         = 0;
    private double           _startTimer      = 0;
    private double           _stopTimer       = 0;
    private double           _stabilizeTimer  = 0;
    private int              _tick            = 0;

    private CylinderStatus[] _cylinders       = Enumerable.Repeat(CylinderStatus.Off, 16).ToArray();
    private readonly List<EngineFault> _faults          = new();
    private readonly List<EngineFault> _injectedFaults  = new();

    // Modbus holding registers — written every tick, read by Modbus TCP slave
    private readonly ushort[] _registers = new ushort[ModbusRegs.RegisterCount];

    private readonly Timer _timer;
    private bool _disposed;

    // ── Fault definitions ─────────────────────────────────────────────────────
    private record FaultDef(
        string Code, string Name, FaultSeverity Sev,
        EngineStatus[] ValidStates,
        bool SuppressDuringStabilize,
        Func<EngineSimulator, bool> Condition);

    private static readonly FaultDef[] FaultDefs =
    [
        new("F001", "HIGH COOLANT TEMP",       FaultSeverity.Critical,
            [EngineStatus.Running], false,
            e => e._cwt > CoolantTempTrip),

        new("F002", "LOW LUBE OIL PRESSURE",   FaultSeverity.Critical,
            [EngineStatus.Running], true,           // suppressed during stabilize
            e => e._oilP < OilPressTrip),

        new("F003", "OVERSPEED",               FaultSeverity.Critical,
            [EngineStatus.Running], true,
            e => e._rpm > OverspeedTrip),

        new("F004", "HIGH EXHAUST GAS TEMP",   FaultSeverity.Warning,
            [EngineStatus.Running], false,
            e => e._egt > EgtWarnTemp),

        new("F005", "LOW FUEL FLOW",           FaultSeverity.Warning,
            [EngineStatus.Running], true,
            e => e._loadPct > 20 && e._fuelFlow < 50),

        new("F006", "LOW BATTERY VOLTAGE",     FaultSeverity.Warning,
            [EngineStatus.Stopped, EngineStatus.Starting,
             EngineStatus.Running, EngineStatus.Stopping, EngineStatus.Fault],
            false,
            e => e._vbat < 22.0),

        new("F007", "HIGH OIL TEMP",           FaultSeverity.Warning,
            [EngineStatus.Running], false,
            e => e._oilT > OilTempWarn),

        new("F008", "CYLINDER MISFIRE",        FaultSeverity.Critical,
            [EngineStatus.Running], true,
            e => e._cylinders.Any(c => c == CylinderStatus.Fault)),
    ];

    // ── Constructor ───────────────────────────────────────────────────────────
    public EngineSimulator(int engineId, string name, int modbusPort, double initialRunHours = 1247.3)
    {
        EngineId    = engineId;
        EngineName  = name;
        ModbusPort  = modbusPort;
        _runHours   = initialRunHours;

        _timer = new Timer(_ => Tick(), null, 250, 250);
    }

    // ── Public register access (for Modbus slave) ─────────────────────────────
    public ushort[] GetRegisters()
    {
        lock (_lock)
            return (ushort[])_registers.Clone();
    }

    public ushort GetRegister(int index)
    {
        lock (_lock)
            return index < _registers.Length ? _registers[index] : (ushort)0;
    }

    /// <summary>
    /// FC06 single-register write from Modbus master or web API.
    /// </summary>
    public void WriteRegister(int index, ushort value)
    {
        lock (_lock)
        {
            switch (index)
            {
                case ModbusRegs.EngineCmd:
                    if (value == 1)      CommandStart();
                    else if (value == 0) CommandStop();
                    else if (value == 0xFFFF) CommandEStop();
                    break;

                case ModbusRegs.LoadPct:
                    _loadPct = Math.Clamp(value / 10, 0, 100);
                    break;

                case ModbusRegs.FaultCode:
                    if (value == 0) ClearFaults();
                    break;
            }
        }
    }

    // ── Public snapshot (no lock held by caller needed) ───────────────────────
    public EngineSnapshot GetSnapshot()
    {
        lock (_lock)
        {
            return new EngineSnapshot
            {
                EngineId       = EngineId,
                EngineName     = EngineName,
                Status         = _status,
                Rpm            = _rpm,
                TargetRpm      = _targetRpm,
                PowerKw        = _kw,
                TorqueKnm      = _torqueKnm,
                ExhaustTempC   = _egt,
                CoolantTempC   = _cwt,
                OilTempC       = _oilT,
                OilPressKpa    = _oilP,
                BoostPressKpa  = _boostP,
                FuelFlowLph    = _fuelFlow,
                BatteryV       = _vbat,
                AlternatorV    = _altV,
                RunHours       = _runHours,
                LoadPercent    = _loadPct,
                StabilizeTimer = _stabilizeTimer,
                StabilizeHold  = StabilizeHold,
                CylinderStatus = (CylinderStatus[])_cylinders.Clone(),
                ActiveFaults   = [.. _faults],
                ModbusPort     = ModbusPort,
            };
        }
    }

    // ── Commands (called externally; acquire lock internally) ─────────────────
    public void Start()  { lock (_lock) CommandStart(); }
    public void Stop()   { lock (_lock) CommandStop();  }
    public void EStop()  { lock (_lock) CommandEStop(); }
    public void SetLoad(int pct) { lock (_lock) _loadPct = Math.Clamp(pct, 0, 100); }

    /// <summary>
    /// Inject a random fault from the catalog (for convenience/backward compat).
    /// </summary>
    public void InjectFault()
    {
        lock (_lock)
        {
            var existingCodes = _injectedFaults.Select(f => f.Code).ToHashSet();
            var pool = FaultCatalog.All.Where(f => !existingCodes.Contains(f.Code)).ToArray();
            if (pool.Length == 0) return;
            var def = pool[_rng.Next(pool.Length)];
            ApplyInjectedFault(def);
        }
    }

    /// <summary>
    /// Inject a specific fault by code. Used by REST API and automated test tools.
    /// Returns a result indicating success or the reason for rejection.
    /// </summary>
    public InjectFaultResult InjectFault(string code)
    {
        lock (_lock)
        {
            if (!FaultCatalog.TryFind(code, out var def))
                return new InjectFaultResult(false, $"Unknown fault code '{code}'. GET /api/faults for the catalog.");

            if (_injectedFaults.Any(f => f.Code.Equals(code, StringComparison.OrdinalIgnoreCase)))
                return new InjectFaultResult(false, $"Fault '{code}' is already active.");

            ApplyInjectedFault(def);
            return new InjectFaultResult(true, $"Fault '{code}' ({def.Name}) injected successfully.");
        }
    }

    /// <summary>
    /// Clear a single injected fault by code. Auto-faults (F001-F008) cannot be
    /// removed this way — fix the underlying condition or call ClearFaultsPublic().
    /// </summary>
    public InjectFaultResult ClearFault(string code)
    {
        lock (_lock)
        {
            var removed = _injectedFaults.RemoveAll(
                f => f.Code.Equals(code, StringComparison.OrdinalIgnoreCase));

            if (removed == 0)
                return new InjectFaultResult(false, $"Fault '{code}' is not currently active.");

            // If no more critical faults and engine is in fault state, remain in fault
            // (caller must explicitly clear all faults or restart to recover)
            return new InjectFaultResult(true, $"Fault '{code}' cleared.");
        }
    }

    // ── Internal: apply a catalog entry as an injected fault (must hold _lock) ──
    private void ApplyInjectedFault(InjectableFaultDef def)
    {
        var fault = new EngineFault(def.Code, def.Name, def.Severity);
        _injectedFaults.Add(fault);

        if (def.FlagsCylinder)
            _cylinders[_rng.Next(16)] = CylinderStatus.Fault;

        if (def.TripsEngine && _status == EngineStatus.Running && _stabilizeTimer <= 0)
            _status = EngineStatus.Fault;
    }

    public void ClearFaults()
    {
        // Must be called under lock OR call the public wrapper
        _faults.Clear();
        _injectedFaults.Clear();
        if (_status == EngineStatus.Fault || _status == EngineStatus.EStop)
            _status = EngineStatus.Stopped;
        _cylinders = _status == EngineStatus.Running
            ? Enumerable.Repeat(CylinderStatus.Ok, 16).ToArray()
            : Enumerable.Repeat(CylinderStatus.Off, 16).ToArray();
    }

    public void ClearFaultsPublic() { lock (_lock) ClearFaults(); }

    // ── Private commands (must be called under lock) ───────────────────────────
    private void CommandStart()
    {
        if (_status is not (EngineStatus.Stopped or EngineStatus.Fault or EngineStatus.EStop))
            return;

        _faults.Clear();
        _injectedFaults.Clear();
        _cylinders     = Enumerable.Repeat(CylinderStatus.Warm, 16).ToArray();
        _rpm           = 0;
        _kw            = 0;
        _torqueKnm     = 0;
        _oilP          = 0;
        _boostP        = 0;
        _fuelFlow      = 0;
        _egt           = 20;
        _startTimer    = 0;
        _stabilizeTimer= 0;
        _targetRpm     = IdleRpm;   // pre-set so first running tick has correct setpoint
        _status        = EngineStatus.Starting;
    }

    private void CommandStop()
    {
        if (_status != EngineStatus.Running) return;
        _loadPct    = 0;
        _stopTimer  = 0;
        _status     = EngineStatus.Stopping;
    }

    private void CommandEStop()
    {
        _loadPct       = 0;
        _status        = EngineStatus.EStop;
        _cylinders     = Enumerable.Repeat(CylinderStatus.Fault, 16).ToArray();
        _faults.Clear();
        _injectedFaults.Clear();
        _faults.Add(new("E001", "EMERGENCY STOP ACTIVATED", FaultSeverity.Critical));
    }

    // ── Physics tick ──────────────────────────────────────────────────────────
    private void Tick()
    {
        EngineSnapshot snapshot;

        lock (_lock)
        {
            _tick++;
            if (_stabilizeTimer > 0)
                _stabilizeTimer = Math.Max(0, _stabilizeTimer - DT);

            switch (_status)
            {
                case EngineStatus.Starting:   TickStarting();  break;
                case EngineStatus.Running:    TickRunning();   break;
                case EngineStatus.Stopping:   TickStopping();  break;
                case EngineStatus.EStop:      TickEStop();     break;
                case EngineStatus.Fault:      TickFault();     break;
                default:                      TickStopped();   break;
            }

            EvaluateFaults();
            WriteRegisters();

            snapshot = new EngineSnapshot
            {
                EngineId       = EngineId,
                EngineName     = EngineName,
                Status         = _status,
                Rpm            = _rpm,
                TargetRpm      = _targetRpm,
                PowerKw        = _kw,
                TorqueKnm      = _torqueKnm,
                ExhaustTempC   = _egt,
                CoolantTempC   = _cwt,
                OilTempC       = _oilT,
                OilPressKpa    = _oilP,
                BoostPressKpa  = _boostP,
                FuelFlowLph    = _fuelFlow,
                BatteryV       = _vbat,
                AlternatorV    = _altV,
                RunHours       = _runHours,
                LoadPercent    = _loadPct,
                StabilizeTimer = _stabilizeTimer,
                StabilizeHold  = StabilizeHold,
                CylinderStatus = (CylinderStatus[])_cylinders.Clone(),
                ActiveFaults   = [.. _faults],
                ModbusPort     = ModbusPort,
            };
        }

        OnTick?.Invoke(snapshot);
    }

    private void TickStarting()
    {
        _startTimer += DT;
        _rpm        = Math.Min(CrankTargetRpm, _rpm + 38 * DT + J(4));
        _oilP       = Math.Min(240, _oilP + 55 * DT + J(5));
        _egt        = Math.Min(160, 20 + _startTimer * 22);
        _cwt        = Math.Min(38,  20 + _startTimer * 2.5);
        _oilT       = Math.Min(32,  20 + _startTimer * 1.8);
        _fuelFlow   = Math.Min(45,  5  + _startTimer * 10);
        _vbat       = Round1(J(23.2, 0.3));
        _altV       = 0;
        _boostP     = 0;
        _kw         = 0;
        _torqueKnm  = 0;

        if (_startTimer >= CrankDuration)
        {
            _targetRpm      = IdleRpm;
            _status         = EngineStatus.Running;
            _stabilizeTimer = StabilizeHold;
            _cylinders      = Enumerable.Repeat(CylinderStatus.Ok, 16).ToArray();
        }
    }

    private void TickRunning()
    {
        double lf = _loadPct / 100.0;

        _targetRpm = IdleRpm + _loadPct * 1.5;
        double rpmErr = _targetRpm - _rpm;
        _rpm = Math.Max(750, Math.Min(MaxRpm,
            _rpm + rpmErr * 0.08 * DT * 60 + J(1.5)));

        _kw        = Math.Max(0, lf * RatedPowerKw + J(20));
        _torqueKnm = _rpm > 10
            ? Math.Round(_kw * 1000 / (_rpm * Math.PI / 30) / 1000 * 10) / 10
            : 0;

        _egt  = Math.Min(700, 350 + lf * 280 + J(8));
        _cwt  = Math.Min(120, 72  + lf * 35  + J(1.5));
        _oilT = Math.Min(130, 68  + lf * 40  + J(1));

        // Exponential ramp for oil pressure and fuel flow
        double oilTarget = 420 + lf * 180;
        _oilP = Math.Min(oilTarget + 20,
            _oilP + (oilTarget - _oilP) * 0.3 * DT * 4 + J(8));

        _boostP = Math.Round(120 + lf * 280 + J(8));

        double ffTarget = 60 + lf * 1040;
        _fuelFlow = Math.Min(ffTarget + 30,
            _fuelFlow + (ffTarget - _fuelFlow) * 0.3 * DT * 4 + J(12));

        _vbat = Round1(J(27.2, 0.2));
        _altV = Round1(J(28.0, 0.3));

        if (_tick % 16 == 0) _runHours += DT / 3600.0;
    }

    private void TickStopping()
    {
        _stopTimer += DT;
        _rpm       = Math.Max(0,   _rpm       - 75  * DT);
        _egt       = Math.Max(20,  _egt       - 14  * DT);
        _cwt       = Math.Max(20,  _cwt       - 2.5 * DT);
        _oilT      = Math.Max(20,  _oilT      - 1.8 * DT);
        _oilP      = Math.Max(0,   _oilP      - 55  * DT);
        _boostP    = Math.Max(0,   _boostP    - 40  * DT);
        _fuelFlow  = Math.Max(0,   _fuelFlow  - 75  * DT);
        _kw        = Math.Max(0,   _kw        - 180 * DT);
        _torqueKnm = Math.Max(0,   _torqueKnm - 4   * DT);
        _altV      = Math.Max(0,   _altV      - 2   * DT);

        if (_rpm <= 5)
        {
            _status    = EngineStatus.Stopped;
            _rpm       = 0; _kw = 0; _torqueKnm = 0;
            _oilP      = 0; _boostP = 0; _fuelFlow = 0; _altV = 0;
            _cylinders = Enumerable.Repeat(CylinderStatus.Off, 16).ToArray();
        }
    }

    private void TickEStop()
    {
        _rpm      = Math.Max(0, _rpm      - 280 * DT);
        _kw       = Math.Max(0, _kw       - 750 * DT);
        _oilP     = Math.Max(0, _oilP     - 140 * DT);
        _boostP   = Math.Max(0, _boostP   - 100 * DT);
        _fuelFlow = 0;
        _altV     = Math.Max(0, _altV     - 5   * DT);
        if (_rpm <= 0) { _rpm = 0; _kw = 0; _torqueKnm = 0; _oilP = 0; _boostP = 0; }
    }

    private void TickFault()
    {
        _rpm      = Math.Max(0, _rpm      - 110 * DT);
        _kw       = Math.Max(0, _kw       - 380 * DT);
        _oilP     = Math.Max(0, _oilP     - 70  * DT);
        _fuelFlow = Math.Max(0, _fuelFlow - 55  * DT);
        _altV     = Math.Max(0, _altV     - 3   * DT);
        if (_rpm <= 0) { _rpm = 0; _kw = 0; _torqueKnm = 0; _oilP = 0; _fuelFlow = 0; }
    }

    private void TickStopped()
    {
        _egt  = Math.Max(20, _egt  - 2   * DT);
        _cwt  = Math.Max(20, _cwt  - 0.8 * DT);
        _oilT = Math.Max(20, _oilT - 0.5 * DT);
        _vbat = Round1(J(24.0, 0.1));
        _altV = 0;
    }

    // ── Fault evaluation ──────────────────────────────────────────────────────
    private void EvaluateFaults()
    {
        bool stabilizing = _stabilizeTimer > 0;
        var prevCodes = _faults.Select(f => f.Code).ToHashSet();

        var autoFaults = FaultDefs
            .Where(d => d.ValidStates.Contains(_status))
            .Where(d => !(stabilizing && d.SuppressDuringStabilize))
            .Where(d => { try { return d.Condition(this); } catch { return false; } })
            .Select(d => new EngineFault(d.Code, d.Name, d.Sev))
            .ToList();

        var autoCodes = autoFaults.Select(f => f.Code).ToHashSet();
        _faults.Clear();
        _faults.AddRange(autoFaults);
        _faults.AddRange(_injectedFaults.Where(f => !autoCodes.Contains(f.Code)));

        // Trip on new critical fault while running outside stabilization window
        if (_status == EngineStatus.Running && !stabilizing
            && _faults.Any(f => f.Severity == FaultSeverity.Critical))
        {
            _status = EngineStatus.Fault;
        }
    }

    // ── Write physics state into Modbus register bank ─────────────────────────
    private void WriteRegisters()
    {
        ushort StatusCode(EngineStatus s) => (ushort)s;

        ushort faultBitmap = 0;
        for (int i = 0; i < _faults.Count && i < 16; i++)
            faultBitmap |= (ushort)(1 << i);

        ushort cylBitmap = 0;
        for (int i = 0; i < 16; i++)
            if (_cylinders[i] == CylinderStatus.Fault)
                cylBitmap |= (ushort)(1 << i);

        int runHrsH = (int)_runHours;
        int runHrsL = (int)((_runHours - runHrsH) * 10);

        _registers[ModbusRegs.EngineCmd]   = StatusCode(_status);
        _registers[ModbusRegs.EngineStatus]= StatusCode(_status);
        _registers[ModbusRegs.SpeedRpm]    = (ushort)Math.Round(_rpm);
        _registers[ModbusRegs.LoadPct]     = (ushort)(_loadPct * 10);
        _registers[ModbusRegs.PowerKw]     = (ushort)Math.Round(Math.Max(0, _kw));
        _registers[ModbusRegs.Torque]      = (ushort)Math.Round(_torqueKnm * 10);
        _registers[ModbusRegs.EgtTemp]     = (ushort)Math.Round(_egt);
        _registers[ModbusRegs.CoolantTemp] = (ushort)Math.Round(_cwt);
        _registers[ModbusRegs.OilTemp]     = (ushort)Math.Round(_oilT);
        _registers[ModbusRegs.OilPress]    = (ushort)Math.Round(Math.Max(0, _oilP));
        _registers[ModbusRegs.BoostPress]  = (ushort)Math.Round(Math.Max(0, _boostP));
        _registers[ModbusRegs.FuelFlow]    = (ushort)Math.Round(Math.Max(0, _fuelFlow));
        _registers[ModbusRegs.BatteryV]    = (ushort)Math.Round(_vbat * 10);
        _registers[ModbusRegs.AlternatorV] = (ushort)Math.Round(_altV * 10);
        _registers[ModbusRegs.FaultCode]   = faultBitmap;
        _registers[ModbusRegs.RunHoursHi]  = (ushort)runHrsH;
        _registers[ModbusRegs.RunHoursLo]  = (ushort)runHrsL;
        _registers[ModbusRegs.CylFaultMap] = cylBitmap;
    }

    // ── Jitter helpers ────────────────────────────────────────────────────────
    private double J(double amt)       => (_rng.NextDouble() - 0.5) * 2 * amt;
    private double J(double v, double amt) => v + J(amt);
    private static double Round1(double v) => Math.Round(v, 1);

    // ── Dispose ───────────────────────────────────────────────────────────────
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _timer.Dispose();
    }
}
