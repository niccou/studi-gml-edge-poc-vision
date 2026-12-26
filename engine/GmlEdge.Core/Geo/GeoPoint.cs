namespace GmlEdge.Core.Geo;

/// <summary>Position in decimal degrees (EN-02, FR-001).</summary>
/// <param name="Latitude">Between -90 and 90.</param>
/// <param name="Longitude">Between -180 and 180.</param>
public readonly record struct GeoPoint(double Latitude, double Longitude)
{
    /// <summary>Tells whether both coordinates are finite and on Earth (EN-09, FR-019). O(1).</summary>
    public bool IsValid => Latitude is >= -90 and <= 90 && Longitude is >= -180 and <= 180;
}
