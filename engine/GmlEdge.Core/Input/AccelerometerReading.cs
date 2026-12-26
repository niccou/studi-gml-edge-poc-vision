using GmlEdge.Core.Safety;

namespace GmlEdge.Core.Input;

/// <summary>One data row: either a measure or the reason why it is ignored (EN-09, FR-019).</summary>
/// <param name="LineNumber">Line in the file, the header being line 1.</param>
/// <param name="Measure">The measure, or null when the row is invalid.</param>
/// <param name="Error">Cause, in French, or null when the row is valid.</param>
public readonly record struct AccelerometerReading(long LineNumber, AccelerometerMeasure? Measure, string? Error);
