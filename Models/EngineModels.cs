namespace Wabtec16V250Sim.Models;

// ── Engine status ─────────────────────────────────────────────────────────────
public enum EngineStatus
{
    Stopped  = 0,
    Starting = 1,
    Running  = 2,
    Stopping = 3,
    Fault    = 4,
    EStop    = 5,
}

// ── Cylinder status ───────────────────────────────────────────────────────────
public enum CylinderStatus { Off, Warm, Ok, Fault }

// ── Fault severity ────────────────────────────────────────────────────────────
public enum FaultSeverity { Warning, Critical }

// ── Active fault record ───────────────────────────────────────────────────────
public record EngineFault(string Code, string Name, FaultSeverity Severity);

/// <summary>
/// Catalog entry for an injectable fault. Includes metadata useful for
/// automated testing tools (does this fault trip the engine? does it
/// flag a specific cylinder?).
/// </summary>
public record InjectableFaultDef(
    string       Code,
    string       Name,
    FaultSeverity Severity,
    string       Description,
    bool         TripsEngine,      // true = engine moves to Fault state when running
    bool         FlagsCylinder     // true = a random cylinder is also flagged
);

/// <summary>
/// Static catalog of all faults that can be externally injected.
/// Automated testing tools should GET /api/faults to retrieve this list
/// rather than hard-coding codes, so any future additions are picked up
/// automatically.
/// </summary>
public static class FaultCatalog
{
    public static readonly IReadOnlyList<InjectableFaultDef> All =
    [
        new("F101", "TURBO SURGE DETECTED",
            FaultSeverity.Warning,
            "Compressor surge event detected in turbocharger inlet. Repeated surges indicate load-step issues or compressor fouling.",
            TripsEngine: false, FlagsCylinder: false),

        new("F102", "INJECTOR TIMING DRIFT — CYL 7",
            FaultSeverity.Warning,
            "Fuel injection timing on cylinder A7 has drifted outside calibration tolerance. Engine continues running; power may be reduced.",
            TripsEngine: false, FlagsCylinder: false),

        new("F103", "CRANKCASE PRESSURE HIGH",
            FaultSeverity.Critical,
            "Crankcase blow-by pressure exceeds 2.5 kPa. Indicates worn piston rings, blocked breather, or excessive cylinder leakage.",
            TripsEngine: true, FlagsCylinder: false),

        new("F104", "FUEL FILTER ΔP HIGH",
            FaultSeverity.Warning,
            "Differential pressure across primary fuel filter exceeds 140 kPa. Filter replacement required; fuel starvation risk at high load.",
            TripsEngine: false, FlagsCylinder: false),

        new("F105", "CAM SENSOR SIGNAL LOSS",
            FaultSeverity.Critical,
            "Camshaft position sensor has lost signal or is out of range. Engine cannot verify valve timing; protection trip initiated.",
            TripsEngine: true, FlagsCylinder: false),

        new("F106", "TURBOCHARGER OVER-TEMP",
            FaultSeverity.Critical,
            "Turbocharger bearing housing temperature exceeds 185°C. Indicates oil starvation or excessive exhaust back-pressure.",
            TripsEngine: true, FlagsCylinder: false),

        new("F107", "INTERCOOLER BYPASS OPEN",
            FaultSeverity.Warning,
            "Intercooler bypass valve has opened unexpectedly. Charge air temperature will rise; de-rating may occur at high load.",
            TripsEngine: false, FlagsCylinder: false),

        new("F108", "OIL MIST DETECTOR ALARM",
            FaultSeverity.Critical,
            "Oil mist concentration in crankcase exceeds safe threshold. Immediate shutdown required to prevent crankcase explosion.",
            TripsEngine: true, FlagsCylinder: false),

        new("F109", "COOLANT LEVEL LOW",
            FaultSeverity.Warning,
            "Expansion tank level sensor indicates coolant below minimum mark. Check for leaks before temperature alarm activates.",
            TripsEngine: false, FlagsCylinder: false),

        new("F110", "FUEL PUMP PRESSURE LOW",
            FaultSeverity.Warning,
            "Fuel transfer pump outlet pressure is below 350 kPa. May indicate pump wear, cavitation, or blocked suction strainer.",
            TripsEngine: false, FlagsCylinder: false),

        new("F111", "CYLINDER MISFIRE — CYL 3",
            FaultSeverity.Critical,
            "Combustion failure detected on cylinder A3 via exhaust thermocouple delta. Cylinder flagged and engine protection trip initiated.",
            TripsEngine: true, FlagsCylinder: true),

        new("F112", "GOVERNOR ACTUATOR FAULT",
            FaultSeverity.Critical,
            "Electronic governor actuator position feedback is outside commanded range. Speed control cannot be guaranteed; trip required.",
            TripsEngine: true, FlagsCylinder: false),

        new("F113", "STARTING AIR PRESSURE LOW",
            FaultSeverity.Warning,
            "Starting air receiver pressure below 1.8 MPa minimum. Engine may fail to crank if pressure drops further.",
            TripsEngine: false, FlagsCylinder: false),

        new("F114", "EXHAUST BACK-PRESSURE HIGH",
            FaultSeverity.Warning,
            "Exhaust manifold back-pressure exceeds 8 kPa. Check for blockage in after-treatment system or exhaust silencer.",
            TripsEngine: false, FlagsCylinder: false),

        new("F115", "WATER IN FUEL DETECTED",
            FaultSeverity.Warning,
            "Water-in-fuel sensor in primary separator has triggered. Drain separator and inspect fuel source immediately.",
            TripsEngine: false, FlagsCylinder: false),
    ];

    // O(1) lookup by code (case-insensitive)
    private static readonly Dictionary<string, InjectableFaultDef> _byCode =
        All.ToDictionary(f => f.Code, StringComparer.OrdinalIgnoreCase);

    public static InjectableFaultDef? Find(string code)
        => _byCode.TryGetValue(code, out var def) ? def : null;

    public static bool TryFind(string code, out InjectableFaultDef def)
    {
        var result = _byCode.TryGetValue(code, out var d);
        def = d!;
        return result;
    }
}

// ── Inject result (returned from InjectFault(code)) ──────────────────────────
public record InjectFaultResult(bool Success, string Message);

// ── Engine state snapshot (thread-safe copy for API / Modbus reads) ───────────
public class EngineSnapshot
{
    public int              EngineId        { get; init; }
    public string           EngineName      { get; init; } = "";
    public EngineStatus     Status          { get; init; }
    public double           Rpm             { get; init; }
    public double           TargetRpm       { get; init; }
    public double           PowerKw         { get; init; }
    public double           TorqueKnm       { get; init; }
    public double           ExhaustTempC    { get; init; }
    public double           CoolantTempC    { get; init; }
    public double           OilTempC        { get; init; }
    public double           OilPressKpa     { get; init; }
    public double           BoostPressKpa   { get; init; }
    public double           FuelFlowLph     { get; init; }
    public double           BatteryV        { get; init; }
    public double           AlternatorV     { get; init; }
    public double           RunHours        { get; init; }
    public int              LoadPercent     { get; init; }
    public double           StabilizeTimer  { get; init; }
    public double           StabilizeHold   { get; init; }
    public CylinderStatus[] CylinderStatus  { get; init; } = [];
    public EngineFault[]    ActiveFaults    { get; init; } = [];
    public int              ModbusPort      { get; init; }
}

// ── Modbus register addresses (0-based, holding registers) ───────────────────
public static class ModbusRegs
{
    public const ushort EngineCmd    = 0;   // 0x0001 — write: 1=start,0=stop,0xFFFF=estop
    public const ushort EngineStatus = 1;   // 0x0002
    public const ushort SpeedRpm     = 2;   // 0x0003
    public const ushort LoadPct      = 3;   // 0x0004  value = percent × 10
    public const ushort PowerKw      = 4;   // 0x0005
    public const ushort Torque       = 5;   // 0x0006  value = kN·m × 10
    public const ushort EgtTemp      = 6;   // 0x0007  °C
    public const ushort CoolantTemp  = 7;   // 0x0008  °C
    public const ushort OilTemp      = 8;   // 0x0009  °C
    public const ushort OilPress     = 9;   // 0x000A  kPa
    public const ushort BoostPress   = 10;  // 0x000B  kPa
    public const ushort FuelFlow     = 11;  // 0x000C  L/h
    public const ushort BatteryV     = 12;  // 0x000D  V × 10
    public const ushort AlternatorV  = 13;  // 0x000E  V × 10
    public const ushort FaultCode    = 14;  // 0x000F  bitmask (bit 0 = fault 0)
    public const ushort RunHoursHi   = 15;  // 0x0010  integer hours (high word)
    public const ushort RunHoursLo   = 16;  // 0x0011  fractional ×10 (low word)
    public const ushort CylFaultMap  = 17;  // 0x0012  bitmask (bit 0 = cyl A1)

    public const ushort RegisterCount = 18;
}
