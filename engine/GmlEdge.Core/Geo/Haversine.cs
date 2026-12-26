namespace GmlEdge.Core.Geo;

/// <summary>Distance on the surface of the Earth, considered as a sphere (EN-05, FR-011).</summary>
public static class Haversine
{
    private const double MetersPerKilometer = 1000;

    /// <summary>Distance between two points, in kilometres (EN-05, FR-011). O(1).</summary>
    public static double DistanceKm(GeoPoint from, GeoPoint to)
    {
        var fromLatitude = double.DegreesToRadians(from.Latitude);
        var toLatitude = double.DegreesToRadians(to.Latitude);
        var halfLatitude = Math.Sin((toLatitude - fromLatitude) / 2);
        var halfLongitude = Math.Sin(double.DegreesToRadians(to.Longitude - from.Longitude) / 2);

        var haversine = halfLatitude * halfLatitude
            + Math.Cos(fromLatitude) * Math.Cos(toLatitude) * halfLongitude * halfLongitude;

        // Rounding may give slightly more than 1 for opposite points, and Asin would return NaN.
        return 2 * Earth.RadiusMeters * Math.Asin(Math.Min(1, Math.Sqrt(haversine))) / MetersPerKilometer;
    }
}
