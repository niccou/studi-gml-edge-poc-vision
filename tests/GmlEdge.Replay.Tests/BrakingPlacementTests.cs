namespace GmlEdge.Replay.Tests;

/// D3: a braking goes on the closest point in time, only when the trace has full date-times.
public class BrakingPlacementTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 26, 11, 0, 0, TimeSpan.Zero);

    private static readonly DateTimeOffset[] Instants = [Start, Start.AddSeconds(10), Start.AddSeconds(20)];

    private static long Micros(DateTimeOffset instant) => (instant - DateTimeOffset.UnixEpoch).Ticks / TimeSpan.TicksPerMicrosecond;

    [Fact]
    public void Without_dates_no_braking_is_placed()
    {
        Assert.Null(BrakingPlacement.Place(Micros(Start), instants: null));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(4, 1)]
    [InlineData(5, 1)]
    [InlineData(6, 2)]
    [InlineData(20, 3)]
    public void A_braking_goes_on_the_closest_point(int secondsAfterStart, int rank)
    {
        Assert.Equal(rank, BrakingPlacement.Place(Micros(Start.AddSeconds(secondsAfterStart)), Instants));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(21)]
    public void A_braking_outside_the_trace_is_not_placed(int secondsAfterStart)
    {
        Assert.Null(BrakingPlacement.Place(Micros(Start.AddSeconds(secondsAfterStart)), Instants));
    }
}
