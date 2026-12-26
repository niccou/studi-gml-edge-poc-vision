namespace GmlEdge.Replay.Tests;

/// D3 end to end: with a dated trace, the Lyon braking (2023-03-15T11:33:25Z) goes on the closest point only.
public sealed class BrakingOnPointTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("braking-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public async Task Only_the_closest_point_is_marked_and_the_braking_is_placed()
    {
        var trace = Path.Combine(_folder, "dated.json");
        File.WriteAllText(trace, """
            [
              { "lat": 45.81, "lon": 4.75, "id": "1", "timestamp": "2023-03-15T12:33:20+01:00" },
              { "lat": 45.80, "lon": 4.78, "id": "2", "timestamp": "2023-03-15T12:33:24+01:00" },
              { "lat": 45.785, "lon": 4.805, "id": "3", "timestamp": "2023-03-15T12:33:30+01:00" }
            ]
            """);
        var options = CommandLine.Parse([
            "--zone", TestFiles.Data("lyon/lyon_polygon.json"), "--gps", trace,
            "--accelerometer", TestFiles.Data("lyon/accelerometer_data.csv"), "--no-open"]);

        var replay = await ReplayBuilder.BuildAsync(options);

        Assert.Equal([false, true, false], replay.Points.Select(point => point.HarshBraking));
        Assert.Equal(2, Assert.Single(replay.Brakings).PointRank);
        Assert.Equal(0, replay.Summary.UnplacedBrakingCount);
    }
}
