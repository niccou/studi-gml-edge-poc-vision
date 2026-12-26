using GmlEdge.Core.Geo;

namespace GmlEdge.Core.Zfe;

/// <summary>Follows the truck and reports each change once (EN-02, EN-07, FR-003, FR-004, FR-005).</summary>
/// <param name="zone">Zone to watch.</param>
/// <param name="warnDistanceMeters">Distance under which the truck is approaching; 0 disables it.</param>
public sealed class ZoneMonitor(Zone zone, double warnDistanceMeters)
{
    /// <summary>State after the last point; far before the first one, so a truck already inside is reported.</summary>
    public ZoneState State { get; private set; } = ZoneState.Far;

    /// <summary>
    /// Handles a new point and returns what must be reported (EN-07, FR-003). O(1) far from the zone, O(V)
    /// otherwise.
    /// </summary>
    public ZoneEvent Update(GeoPoint point)
    {
        var previous = State;
        State = zone.Locate(point, warnDistanceMeters);

        return (previous, State) switch
        {
            (not ZoneState.Inside, ZoneState.Inside) => ZoneEvent.Entry,
            (ZoneState.Inside, not ZoneState.Inside) => ZoneEvent.Exit,
            (ZoneState.Far, ZoneState.Approaching) => ZoneEvent.Approach,
            _ => ZoneEvent.None,
        };
    }

    /// <summary>Distance from a point to the closest side of the zone (EN-07, FR-005). O(V).</summary>
    public double DistanceToEdgeMeters(GeoPoint point) => zone.DistanceToEdgeMeters(point);
}
