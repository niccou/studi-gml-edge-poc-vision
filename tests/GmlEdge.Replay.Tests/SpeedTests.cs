namespace GmlEdge.Replay.Tests;

/// D2, D6: speed comes from the trace in m/s and is written in km/h; it is never computed from positions.
public sealed class SpeedTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("speed-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private async Task<IReadOnlyList<ReplayPoint>> PointsAsync(string json)
    {
        var trace = Path.Combine(_folder, "trace.json");
        File.WriteAllText(trace, json);
        var options = CommandLine.Parse(["--zone", TestFiles.Data("lyon/lyon_polygon.json"), "--gps", trace, "--no-open"]);
        return (await ReplayBuilder.BuildAsync(options)).Points;
    }

    [Fact]
    public async Task The_converted_trace_speed_is_multiplied_by_3_6()
    {
        var options = CommandLine.Parse([
            "--zone", TestFiles.Data("lille/zfe-lille.json"), "--gps", TestFiles.TestData("lille-approche/gps.json"), "--no-open"]);

        var speeds = (await ReplayBuilder.BuildAsync(options)).Points.Select(point => point.SpeedKmh).ToList();

        Assert.Equal(6, speeds.Count);
        Assert.Equal(50.04, speeds[0]!.Value, 6);
        Assert.Equal(45, speeds[3]!.Value, 6);
        Assert.Null(speeds[4]);
        Assert.Equal(34.92, speeds[5]!.Value, 6);
    }

    [Fact]
    public async Task Missing_null_or_non_numeric_speed_gives_null()
    {
        var points = await PointsAsync("""
            [
              { "lat": 45.81, "lon": 4.75, "timestamp": "08:00:00" },
              { "lat": 45.80, "lon": 4.78, "timestamp": "08:00:10", "speed": null },
              { "lat": 45.79, "lon": 4.79, "timestamp": "08:00:20", "speed": "vite" },
              { "lat": 45.785, "lon": 4.805, "timestamp": "08:00:30", "speed": -1 }
            ]
            """);

        Assert.All(points, point => Assert.Null(point.SpeedKmh));
    }

    [Fact]
    public async Task No_speed_is_computed_from_the_positions()
    {
        var points = await PointsAsync("""
            [
              { "lat": 45.81, "lon": 4.75, "timestamp": "08:00:00", "speed": 0 },
              { "lat": 45.70, "lon": 4.90, "timestamp": "08:00:10" }
            ]
            """);

        Assert.Equal(0, points[0].SpeedKmh);
        Assert.Null(points[1].SpeedKmh);
    }
}
