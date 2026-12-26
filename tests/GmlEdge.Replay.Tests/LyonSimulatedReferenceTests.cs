namespace GmlEdge.Replay.Tests;

/// Reference of the simulated 1 Hz Lyon trace (data/lyon-simule/): same path as the exam statement,
/// one point per second, so the engine detects the entry at the edge instead of more than 2 km late.
public class LyonSimulatedReferenceTests
{
    private static async Task<ReplayFile> BuildAsync() => await ReplayBuilder.BuildAsync(TestFiles.LyonSimulated());

    [Fact]
    public async Task Levels_go_0_then_1_at_rank_134_then_2_at_rank_204_then_3_at_rank_243()
    {
        var points = (await BuildAsync()).Points;

        var changes = points.Where((point, index) => index == 0 || point.AlertLevel != points[index - 1].AlertLevel)
            .Select(point => (point.Rank, point.AlertLevel));
        Assert.Equal([(1, 0), (134, 1), (204, 2), (243, 3)], changes);
    }

    [Fact]
    public async Task Level_1_at_about_1992_m_level_2_at_about_491_m_entry_8_m_after_the_edge()
    {
        var points = (await BuildAsync()).Points;

        Assert.Equal(("OUT", 1), (points[133].ZfeState, points[133].AlertLevel));
        Assert.InRange(points[133].DistanceToEdgeMeters, 1991, 1993);
        Assert.Equal(("APPROACH", "APPROACH"), (points[203].ZfeState, points[203].ZoneEvent));
        Assert.InRange(points[203].DistanceToEdgeMeters, 490, 492);
        Assert.Equal(("IN", "ENTRY"), (points[242].ZfeState, points[242].ZoneEvent));
        Assert.InRange(points[242].DistanceToEdgeMeters, 7, 9);
    }

    [Fact]
    public async Task Trace_of_582_points_at_90_then_50_km_h_without_accelerometer()
    {
        var replay = await BuildAsync();

        Assert.Equal(new ReplaySummary(582, 581, new PointsByState(203, 39, 340), 0, "absent", 0), replay.Summary);
        Assert.Equal(90, replay.Points[0].SpeedKmh!.Value, 6);
        Assert.Equal(50.04, replay.Points[242].SpeedKmh!.Value, 6);
        Assert.Equal(0, replay.Points[^1].SpeedKmh!.Value, 6);
    }
}
