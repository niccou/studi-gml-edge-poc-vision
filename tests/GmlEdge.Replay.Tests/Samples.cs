namespace GmlEdge.Replay.Tests;

/// Small valid replay values for the format tests.
internal static class Samples
{
    public static ReplayPoint Point() => new(
        Rank: 1, Id: "1", Time: "08:00:00", T: 0, Lat: 45.81, Lon: 4.75, SpeedKmh: null,
        ZfeState: "APPROACH", ZoneEvent: "APPROACH", DistanceToEdgeMeters: 451, AlertLevel: 2, HarshBraking: false);

    public static ReplayFile Replay() => new(
        FormatVersion: 1,
        Engine: new EngineVersion("v1.0-remise", "a726591b0908a7ac5ac5df2422807f796de58ab7"),
        Parameters: new ReplayParameters(2000, 500, -2.5m, 300, 2000),
        Zone: new ReplayZone("lyon_polygon", [[45.78, 4.8], [45.79, 4.86], [45.75, 4.88]], ClosedAutomatically: false),
        Points: [Point(), Point() with { Rank = 2, T = 10 }],
        Brakings: [],
        Summary: new ReplaySummary(2, 10, new PointsByState(0, 2, 0), 0, "absent", 0));
}
