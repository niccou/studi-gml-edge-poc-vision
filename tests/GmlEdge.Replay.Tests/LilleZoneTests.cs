namespace GmlEdge.Replay.Tests;

/// MEL zone read whole (D5) with a fictive Sensor Logger trace converted by scripts/convertir-sensorlogger.cs.
public class LilleZoneTests
{
    private static ExporterOptions Options(bool withAccelerometer = true)
    {
        List<string> arguments =
        [
            "--zone", TestFiles.Data("lille/zfe-lille.json"), "--gps", TestFiles.TestData("lille-approche/gps.json"), "--no-open",
        ];
        if (withAccelerometer)
        {
            arguments.AddRange(["--accelerometer", TestFiles.TestData("lille-approche/accel.csv")]);
        }

        return CommandLine.Parse(arguments);
    }

    [Fact]
    public async Task The_whole_MEL_contour_is_kept()
    {
        var replay = await ReplayBuilder.BuildAsync(Options(withAccelerometer: false));

        Assert.Equal("zfe-lille", replay.Zone.Name);
        Assert.Equal(2832, replay.Zone.Vertices.Count);
        Assert.False(replay.Zone.ClosedAutomatically);
    }

    [Fact]
    public async Task Each_alert_level_comes_from_the_two_engine_monitors()
    {
        var points = (await ReplayBuilder.BuildAsync(Options(withAccelerometer: false))).Points;

        Assert.Equal(
            [("OUT", 0), ("OUT", 1), ("OUT", 1), ("APPROACH", 2), ("IN", 3), ("IN", 3)],
            points.Select(point => (point.ZfeState, point.AlertLevel)));
        Assert.InRange(points[1].DistanceToEdgeMeters, 500, 2000);
        Assert.InRange(points[3].DistanceToEdgeMeters, 0, 500);
        Assert.Equal(["NONE", "NONE", "NONE", "APPROACH", "ENTRY", "NONE"], points.Select(point => point.ZoneEvent));
    }

    [Fact]
    public async Task The_converted_braking_goes_on_the_closest_point()
    {
        var replay = await ReplayBuilder.BuildAsync(Options());

        var braking = Assert.Single(replay.Brakings);
        Assert.Equal(4, braking.PointRank);
        Assert.Equal([4], replay.Points.Where(point => point.HarshBraking).Select(point => point.Rank));
        Assert.Equal(0, replay.Summary.UnplacedBrakingCount);
    }
}
