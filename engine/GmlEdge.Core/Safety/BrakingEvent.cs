namespace GmlEdge.Core.Safety;

/// <summary>One harsh braking (EN-04, EN-08, FR-014).</summary>
/// <param name="StartMicroseconds">Unix time of the first filtered measure under the threshold.</param>
/// <param name="LowestAcceleration">Lowest filtered acceleration, in m/s².</param>
public sealed record BrakingEvent(long StartMicroseconds, decimal LowestAcceleration);
