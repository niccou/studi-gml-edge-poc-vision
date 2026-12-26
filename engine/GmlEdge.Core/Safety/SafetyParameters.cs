namespace GmlEdge.Core.Safety;

/// <summary>Settings of the braking detection (EN-04, FR-010).</summary>
/// <param name="ThresholdMps2">A braking is harsh strictly under this filtered acceleration, in m/s².</param>
/// <param name="SmoothingWindowMs">Window of the moving average; 0 keeps the raw values.</param>
/// <param name="RefractoryPeriodMs">Time after the start of a braking during which no other one is counted.</param>
public sealed record SafetyParameters(decimal ThresholdMps2, int SmoothingWindowMs, int RefractoryPeriodMs);
