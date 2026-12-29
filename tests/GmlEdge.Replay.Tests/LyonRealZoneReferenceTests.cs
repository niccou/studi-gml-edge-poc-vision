namespace GmlEdge.Replay.Tests;

/// Reference of the official Lyon zone (data/lyon-reel/) with the simulated 1 Hz trace. The straight
/// path of the exam statement crosses the real edge five times.
public class LyonRealZoneReferenceTests
{
    [Fact]
    public async Task Straight_path_enters_three_times_and_leaves_twice()
    {
        var replay = await ReplayBuilder.BuildAsync(TestFiles.LyonRealZone());

        var crossings = replay.Points.Where(point => point.ZoneEvent is "ENTRY" or "EXIT")
            .Select(point => (point.Rank, point.ZoneEvent));
        Assert.Equal([(70, "ENTRY"), (77, "EXIT"), (176, "ENTRY"), (200, "EXIT"), (204, "ENTRY")], crossings);
        Assert.Equal(new PointsByState(49, 123, 410), replay.Summary.PointsByState);
    }
}
