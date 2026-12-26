namespace GmlEdge.Replay.Tests;

/// Reference scenario of the exam statement (constitution, principle VI; spec SC-002).
public class LyonReferenceTests
{
    private static async Task<ReplayFile> BuildAsync() => await ReplayBuilder.BuildAsync(TestFiles.Lyon());

    [Fact]
    public async Task Points_1_and_2_are_outside_at_level_0()
    {
        var replay = await BuildAsync();

        foreach (var point in replay.Points.Take(2))
        {
            Assert.Equal("OUT", point.ZfeState);
            Assert.Equal(0, point.AlertLevel);
        }
    }

    [Fact]
    public async Task Point_3_is_approaching_at_about_450_m_at_level_2()
    {
        var point = (await BuildAsync()).Points[2];

        Assert.Equal(3, point.Rank);
        Assert.Equal("APPROACH", point.ZfeState);
        Assert.Equal("APPROACH", point.ZoneEvent);
        Assert.InRange(point.DistanceToEdgeMeters, 405, 495);
        Assert.Equal(2, point.AlertLevel);
    }

    [Fact]
    public async Task Point_4_enters_the_zone_at_level_3_and_point_5_stays_inside()
    {
        var replay = await BuildAsync();

        Assert.Equal(("IN", "ENTRY", 3), (replay.Points[3].ZfeState, replay.Points[3].ZoneEvent, replay.Points[3].AlertLevel));
        Assert.Equal(("IN", "NONE", 3), (replay.Points[4].ZfeState, replay.Points[4].ZoneEvent, replay.Points[4].AlertLevel));
    }

    [Fact]
    public async Task Lyon_has_no_speed_and_one_unplaced_braking()
    {
        var replay = await BuildAsync();

        Assert.All(replay.Points, point => Assert.Null(point.SpeedKmh));
        Assert.All(replay.Points, point => Assert.False(point.HarshBraking));
        var braking = Assert.Single(replay.Brakings);
        Assert.Equal(-3.45m, braking.AccelerationYMps2);
        Assert.Null(braking.PointRank);
    }

    [Fact]
    public async Task Summary_and_parameters_describe_the_trip()
    {
        var replay = await BuildAsync();

        Assert.Equal(new ReplaySummary(5, 40, new PointsByState(2, 1, 2), 1, "present", 1), replay.Summary);
        Assert.Equal(2000, replay.Parameters.Level1WarnDistanceMeters);
        Assert.Equal(500, replay.Parameters.Level2WarnDistanceMeters);
        Assert.Equal(-2.5m, replay.Parameters.BrakingThresholdMps2);
    }

    [Fact]
    public async Task Without_accelerometer_the_summary_says_absent()
    {
        var replay = await ReplayBuilder.BuildAsync(TestFiles.Lyon(withAccelerometer: false));

        Assert.Equal("absent", replay.Summary.Accelerometer);
        Assert.Empty(replay.Brakings);
    }
}
