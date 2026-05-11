using Wabtec16V250Sim.Models;
using Wabtec16V250Sim.Modbus;
using Wabtec16V250Sim.Simulation;
using Wabtec16V250Sim.Web;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using System.Text.Json.Serialization;

// ── Parse CLI arguments ───────────────────────────────────────────────────────
int engineCount  = GetArg(args, "--engines",   1,  1, 16);
int basePort     = GetArg(args, "--base-port", 502, 1, 65000);
int webPort      = GetArg(args, "--web-port",  8080, 80, 65535);
byte unitId      = 1;

static int GetArg(string[] args, string flag, int def, int min, int max)
{
    int idx = Array.IndexOf(args, flag);
    if (idx >= 0 && idx + 1 < args.Length && int.TryParse(args[idx + 1], out int v))
        return Math.Clamp(v, min, max);
    return def;
}

// ── Build ASP.NET Core application ───────────────────────────────────────────
var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls($"http://0.0.0.0:{webPort}");
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.SetMinimumLevel(LogLevel.Information);

builder.Services.ConfigureHttpJsonOptions(opts =>
{
    opts.SerializerOptions.PropertyNamingPolicy   = JsonNamingPolicy.CamelCase;
    opts.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
});

builder.Services.AddSingleton<EngineRegistry>();

var app = builder.Build();

// ── Create engines and Modbus slaves ─────────────────────────────────────────
var registry = app.Services.GetRequiredService<EngineRegistry>();
var logger   = app.Services.GetRequiredService<ILogger<EngineSimulator>>();

Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("  ========================================================");
Console.WriteLine("   WABTEC 16V250 ENGINE SIMULATOR");
Console.WriteLine("   Multi-Instance / Modbus TCP / REST API");
Console.WriteLine("  ========================================================");
Console.ResetColor();

for (int i = 0; i < engineCount; i++)
{
    int port      = basePort + i;
    double runHrs = 1247.3 + i * 312.5;
    string name   = engineCount == 1 ? "ENGINE-01" : $"ENGINE-{i + 1:D2}";

    var engine = new EngineSimulator(i + 1, name, port, runHrs);
    var slave  = new ModbusTcpSlave(engine, port, unitId, logger);

    registry.AddEngine(engine, slave);
    slave.Start();

    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine($"  [{name}]  Modbus TCP port {port}  unit {unitId}  hours {runHrs:F1}");
    Console.ResetColor();
}

Console.WriteLine();
Console.ForegroundColor = ConsoleColor.Yellow;
Console.WriteLine($"  Web UI   -> http://localhost:{webPort}");
Console.WriteLine($"  REST API -> http://localhost:{webPort}/api/engines");
Console.WriteLine();
Console.ResetColor();

// ── Serve embedded web UI ─────────────────────────────────────────────────────
app.MapGet("/", () => Results.Content(EmbeddedUi.Html, "text/html"));

// ── REST API ──────────────────────────────────────────────────────────────────
app.MapGet("/api/engines", (EngineRegistry reg) =>
    Results.Ok(reg.Engines.Select(e => BuildResponse(e)).ToArray()));

app.MapGet("/api/engine/{id:int}", (int id, EngineRegistry reg) =>
{
    var engine = reg.GetEngine(id);
    return engine is null ? Results.NotFound() : Results.Ok(BuildResponse(engine));
});

app.MapPost("/api/engine/{id:int}/{action}", (int id, string action, EngineRegistry reg) =>
{
    var engine = reg.GetEngine(id);
    if (engine is null) return Results.NotFound($"Engine {id} not found");
    switch (action.ToLowerInvariant())
    {
        case "start":        engine.Start();              break;
        case "stop":         engine.Stop();               break;
        case "estop":        engine.EStop();              break;
        case "injectfault":  engine.InjectFault();        break;
        case "clearfaults":  engine.ClearFaultsPublic();  break;
        default:             return Results.BadRequest($"Unknown action: {action}");
    }
    return Results.Ok();
});

app.MapPost("/api/engine/{id:int}/load", (int id, [FromQuery] int pct, EngineRegistry reg) =>
{
    var engine = reg.GetEngine(id);
    if (engine is null) return Results.NotFound();
    engine.SetLoad(pct);
    return Results.Ok();
});

app.MapPut("/api/engine/{id:int}/register/{addr:int}",
    (int id, int addr, [FromQuery] int value, EngineRegistry reg) =>
{
    var engine = reg.GetEngine(id);
    if (engine is null) return Results.NotFound();
    if (addr < 0 || addr >= ModbusRegs.RegisterCount) return Results.BadRequest("Address out of range");
    engine.WriteRegister(addr, (ushort)Math.Clamp(value, 0, 65535));
    return Results.Ok();
});

app.MapGet("/api/engine/{id:int}/registers", (int id, EngineRegistry reg) =>
{
    var engine = reg.GetEngine(id);
    return engine is null ? Results.NotFound() : Results.Ok(engine.GetRegisters());
});

// ── Fault catalog & specific fault injection ───────────────────────────────────

// GET /api/faults — full injectable fault catalog
// Automated test tools should call this to discover available fault codes
// rather than hard-coding them.
app.MapGet("/api/faults", () =>
    Results.Ok(FaultCatalog.All.Select(f => new
    {
        f.Code, f.Name,
        Severity    = f.Severity.ToString(),
        SeverityInt = (int)f.Severity,
        f.Description,
        f.TripsEngine,
        f.FlagsCylinder,
    })));

// POST /api/engine/{id}/fault/{code} — inject a specific named fault
// Returns 200 OK on success, 400 Bad Request if code unknown or already active,
// 404 Not Found if engine id is invalid.
// Body is empty; all information is in the path.
app.MapPost("/api/engine/{id:int}/fault/{code}", (int id, string code, EngineRegistry reg) =>
{
    var engine = reg.GetEngine(id);
    if (engine is null) return Results.NotFound($"Engine {id} not found.");

    var result = engine.InjectFault(code);
    return result.Success
        ? Results.Ok(new { result.Success, result.Message })
        : Results.BadRequest(new { result.Success, result.Message });
});

// DELETE /api/engine/{id}/fault/{code} — clear a single specific injected fault
// Only clears externally-injected faults; physics-derived faults (F001-F008)
// clear themselves when the condition resolves.
app.MapDelete("/api/engine/{id:int}/fault/{code}", (int id, string code, EngineRegistry reg) =>
{
    var engine = reg.GetEngine(id);
    if (engine is null) return Results.NotFound($"Engine {id} not found.");

    var result = engine.ClearFault(code);
    return result.Success
        ? Results.Ok(new { result.Success, result.Message })
        : Results.BadRequest(new { result.Success, result.Message });
});

// DELETE /api/engine/{id}/faults — clear all faults (existing endpoint, mapped here too for REST consistency)
app.MapDelete("/api/engine/{id:int}/faults", (int id, EngineRegistry reg) =>
{
    var engine = reg.GetEngine(id);
    if (engine is null) return Results.NotFound($"Engine {id} not found.");
    engine.ClearFaultsPublic();
    return Results.Ok(new { Success = true, Message = "All faults cleared." });
});

app.Lifetime.ApplicationStopping.Register(() =>
{
    registry.Dispose();
    Console.WriteLine("\n  Shutting down — all engines stopped.");
});

app.Run();

// ── Response builder ──────────────────────────────────────────────────────────
static object BuildResponse(EngineSimulator engine)
{
    var snap = engine.GetSnapshot();
    var regs = engine.GetRegisters();
    return new
    {
        snap.EngineId, snap.EngineName, snap.Status,
        snap.Rpm, snap.TargetRpm, snap.PowerKw, snap.TorqueKnm,
        snap.ExhaustTempC, snap.CoolantTempC, snap.OilTempC,
        snap.OilPressKpa, snap.BoostPressKpa, snap.FuelFlowLph,
        snap.BatteryV, snap.AlternatorV, snap.RunHours, snap.LoadPercent,
        snap.StabilizeTimer, snap.StabilizeHold,
        snap.CylinderStatus,
        ActiveFaults = snap.ActiveFaults.Select(f => new
            { f.Code, f.Name, Severity = (int)f.Severity }),
        snap.ModbusPort,
        ModbusRegisters = regs,
    };
}
