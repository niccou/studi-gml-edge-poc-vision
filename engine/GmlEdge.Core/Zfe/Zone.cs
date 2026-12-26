using GmlEdge.Core.Geo;

namespace GmlEdge.Core.Zfe;

/// <summary>
/// Low-emission zone (EN-01, EN-02, FR-002). The polygon is converted once to metres on a local plane, so that
/// the bounding box, the distances and the ray casting share the same unit.
/// </summary>
public sealed class Zone
{
    private const double OnSideToleranceMeters = 0.01;
    private const double RadiansPerDegree = Math.PI / 180;

    private readonly PlanePoint[] _corners;
    private readonly GeoPoint _origin;
    private readonly double _longitudeScale;

    /// <summary>Prepares the plane and the bounding box (EN-01, FR-002). O(V) in time and memory.</summary>
    /// <param name="vertices">Valid vertices; the last one may repeat the first one.</param>
    public Zone(IReadOnlyList<GeoPoint> vertices)
    {
        Vertices = vertices;
        _origin = new GeoPoint(vertices.Average(vertex => vertex.Latitude), vertices[0].Longitude);
        // A degree of longitude gets shorter away from the equator.
        _longitudeScale = Math.Cos(_origin.Latitude * RadiansPerDegree);
        _corners = [.. vertices.Select(ToPlane)];
        BoundingBox = new BoundingBox(
            _corners.Min(corner => corner.X),
            _corners.Min(corner => corner.Y),
            _corners.Max(corner => corner.X),
            _corners.Max(corner => corner.Y));
    }

    /// <summary>Vertices in degrees, in file order (EN-02, FR-001).</summary>
    public IReadOnlyList<GeoPoint> Vertices { get; }

    /// <summary>Bounding box, computed once (EN-01, FR-002).</summary>
    public BoundingBox BoundingBox { get; }

    /// <summary>
    /// Locates a point (EN-01, FR-002, FR-005). O(1) when it is outside the widened bounding box, which is the
    /// usual case on the road; O(V) otherwise.
    /// </summary>
    /// <param name="point">Valid GPS point.</param>
    /// <param name="warnDistanceMeters">Distance under which the truck is approaching; 0 disables it.</param>
    public ZoneState Locate(GeoPoint point, double warnDistanceMeters)
    {
        var position = ToPlane(point);
        var margin = Math.Max(warnDistanceMeters, OnSideToleranceMeters);
        if (!BoundingBox.Contains(position.X, position.Y, margin))
        {
            return ZoneState.Far;
        }

        var distance = DistanceToEdge(position);
        if (distance <= OnSideToleranceMeters || IsInsideByRayCasting(position))
        {
            return ZoneState.Inside;
        }

        return distance < warnDistanceMeters ? ZoneState.Approaching : ZoneState.Far;
    }

    /// <summary>Tells whether a point is in the bounding box itself (EN-01, FR-002). O(1).</summary>
    public bool IsInBoundingBox(GeoPoint point)
    {
        var position = ToPlane(point);
        return BoundingBox.Contains(position.X, position.Y, margin: 0);
    }

    /// <summary>Distance to the closest side, whether the point is inside or outside (EN-07, FR-005). O(V).</summary>
    public double DistanceToEdgeMeters(GeoPoint point) => DistanceToEdge(ToPlane(point));

    // Even-odd rule: a ray cast from the point towards the east crosses the sides an odd number of times
    // when the point is inside.
    private bool IsInsideByRayCasting(PlanePoint point)
    {
        if (!BoundingBox.Contains(point.X, point.Y, margin: 0))
        {
            return false;
        }

        var isInside = false;
        var start = _corners[^1];
        foreach (var end in _corners)
        {
            // The strict comparison on one side only counts a shared vertex once.
            var crossesTheLatitude = start.Y > point.Y != end.Y > point.Y;
            if (crossesTheLatitude
                && point.X < start.X + (point.Y - start.Y) / (end.Y - start.Y) * (end.X - start.X))
            {
                isInside = !isInside;
            }

            start = end;
        }

        return isInside;
    }

    private double DistanceToEdge(PlanePoint point)
    {
        var closest = double.PositiveInfinity;
        var start = _corners[^1];
        foreach (var end in _corners)
        {
            closest = Math.Min(closest, DistanceToSide(point, start, end));
            start = end;
        }

        return closest;
    }

    private static double DistanceToSide(PlanePoint point, PlanePoint start, PlanePoint end)
    {
        var (sideX, sideY) = (end.X - start.X, end.Y - start.Y);
        var squaredLength = sideX * sideX + sideY * sideY;
        // The side that closes an already closed polygon has no length.
        var ratio = squaredLength > 0
            ? Math.Clamp(((point.X - start.X) * sideX + (point.Y - start.Y) * sideY) / squaredLength, 0, 1)
            : 0;
        return double.Hypot(point.X - start.X - ratio * sideX, point.Y - start.Y - ratio * sideY);
    }

    private PlanePoint ToPlane(GeoPoint point) => new(
        (point.Longitude - _origin.Longitude) * RadiansPerDegree * Earth.RadiusMeters * _longitudeScale,
        (point.Latitude - _origin.Latitude) * RadiansPerDegree * Earth.RadiusMeters);

    private readonly record struct PlanePoint(double X, double Y);
}
