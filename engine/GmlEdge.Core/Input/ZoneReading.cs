using GmlEdge.Core.Geo;

namespace GmlEdge.Core.Input;

/// <summary>Content of a polygon file (EN-02, FR-001).</summary>
/// <param name="Vertices">Vertices in file order, all valid, at least three of them distinct.</param>
/// <param name="WasClosedAutomatically">True when the last vertex does not repeat the first one.</param>
public sealed record ZoneReading(IReadOnlyList<GeoPoint> Vertices, bool WasClosedAutomatically);
