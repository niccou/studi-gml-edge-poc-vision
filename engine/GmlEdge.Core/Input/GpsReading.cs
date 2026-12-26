using GmlEdge.Core.Geo;

namespace GmlEdge.Core.Input;

/// <summary>Valid point of a GPS trace (EN-02, FR-001).</summary>
/// <param name="Position">Checked position.</param>
/// <param name="Id">Identifier, for display only.</param>
/// <param name="Time">Time as written in the file, for display only.</param>
public sealed record GpsPoint(GeoPoint Position, string? Id, string? Time);

/// <summary>One element of a GPS trace: either a point or the reason why it is ignored (EN-09, FR-019).</summary>
/// <param name="Rank">Position in the file, starting at 1.</param>
/// <param name="Point">The point, or null when it is invalid.</param>
/// <param name="Error">Cause, in French, or null when the point is valid.</param>
public sealed record GpsReading(int Rank, GpsPoint? Point, string? Error);
