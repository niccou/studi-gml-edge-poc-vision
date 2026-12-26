namespace GmlEdge.Replay.Tests;

public class TraceTimeTests
{
    [Fact]
    public void Clock_times_become_seconds_since_the_first_point()
    {
        var times = TraceTime.Parse(["08:00:00", "08:00:10", "08:00:40"]);

        Assert.Equal([0, 10, 40], times.Seconds);
        Assert.Null(times.Instants);
    }

    [Fact]
    public void Iso_times_with_offset_become_seconds_and_instants()
    {
        var times = TraceTime.Parse(["2026-12-26T12:53:20+01:00", "2026-12-26T11:53:21Z", "2026-12-26T12:53:22.500+01:00"]);

        Assert.Equal([0, 1, 2.5], times.Seconds);
        Assert.NotNull(times.Instants);
        Assert.Equal(new DateTimeOffset(2026, 12, 26, 11, 53, 20, TimeSpan.Zero), times.Instants[0]);
    }

    [Fact]
    public void Equal_times_are_accepted()
    {
        Assert.Equal([0, 0], TraceTime.Parse(["08:00:00", "08:00:00"]).Seconds);
    }

    [Theory]
    [InlineData(null, "point 2 : heure absente")]
    [InlineData("", "point 2 : heure absente")]
    [InlineData("8h00", "point 2 : heure illisible « 8h00 »")]
    [InlineData("2026-12-26T12:53:20", "point 2 : heure illisible « 2026-12-26T12:53:20 »")]
    [InlineData("07:59:59", "point 2 : heure qui recule")]
    public void A_bad_time_names_the_point(string? second, string message)
    {
        var error = Assert.Throws<ReplayInputException>(() => TraceTime.Parse(["08:00:00", second]));

        Assert.Equal(message, error.Message);
    }

    [Fact]
    public void Mixed_formats_are_refused()
    {
        var error = Assert.Throws<ReplayInputException>(() => TraceTime.Parse(["08:00:00", "2026-12-26T08:00:10Z"]));

        Assert.Equal("point 2 : format d'heure différent du premier point", error.Message);
    }
}
