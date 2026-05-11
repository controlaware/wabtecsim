using Wabtec16V250Sim.Models;
using Wabtec16V250Sim.Modbus;
using Wabtec16V250Sim.Simulation;

namespace Wabtec16V250Sim.Web;

/// <summary>
/// Owns all EngineSimulator and ModbusTcpSlave instances.
/// Registered as a singleton in DI.
/// </summary>
public sealed class EngineRegistry : IDisposable
{
    private readonly List<EngineSimulator>  _engines = new();
    private readonly List<ModbusTcpSlave>   _slaves  = new();

    public IReadOnlyList<EngineSimulator> Engines => _engines;

    public void AddEngine(EngineSimulator engine, ModbusTcpSlave slave)
    {
        _engines.Add(engine);
        _slaves.Add(slave);
    }

    public EngineSimulator? GetEngine(int id)
        => _engines.FirstOrDefault(e => e.EngineId == id);

    public IEnumerable<EngineSnapshot> GetAllSnapshots()
        => _engines.Select(e => e.GetSnapshot());

    public void Dispose()
    {
        foreach (var s in _slaves)  s.Dispose();
        foreach (var e in _engines) e.Dispose();
    }
}
