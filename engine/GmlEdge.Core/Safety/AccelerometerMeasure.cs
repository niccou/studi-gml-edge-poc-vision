namespace GmlEdge.Core.Safety;

/// <summary>One accelerometer measure, in m/s² (EN-03, FR-006).</summary>
/// <param name="TimestampMicroseconds">Unix time in microseconds.</param>
/// <param name="X">Lateral acceleration.</param>
/// <param name="Y">Front-to-back acceleration, negative when braking.</param>
/// <param name="Z">Vertical acceleration.</param>
public readonly record struct AccelerometerMeasure(long TimestampMicroseconds, decimal X, decimal Y, decimal Z);
