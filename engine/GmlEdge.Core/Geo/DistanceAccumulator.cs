namespace GmlEdge.Core.Geo;

/// <summary>Adds up the distance between successive points (EN-05, FR-011).</summary>
public sealed class DistanceAccumulator
{
    private GeoPoint? _previous;

    /// <summary>Distance so far, or null with less than two points (EN-05, FR-013).</summary>
    public double? Kilometers { get; private set; }

    /// <summary>Adds a valid point (EN-05, EN-11, FR-011). O(1) in time and memory.</summary>
    public void Add(GeoPoint point)
    {
        if (_previous is { } previous)
        {
            Kilometers = (Kilometers ?? 0) + Haversine.DistanceKm(previous, point);
        }

        _previous = point;
    }
}
