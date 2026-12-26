namespace GmlEdge.Replay.Tests;

public class CommandLineTests
{
    [Fact]
    public void Defaults_follow_the_contract()
    {
        var options = CommandLine.Parse(["--zone", "z.json", "--gps", "g.json"]);

        Assert.Equal("z.json", options.Zone);
        Assert.Equal("g.json", options.Gps);
        Assert.Null(options.Accelerometer);
        Assert.Equal(Path.Combine("viewer", "replay.json"), options.Output);
        Assert.Equal(2000, options.Level1DistanceMeters);
        Assert.Equal(500, options.Level2DistanceMeters);
        Assert.Equal(-2.5m, options.ThresholdMps2);
        Assert.Equal(300, options.WindowMs);
        Assert.Equal(2000, options.RefractoryMs);
        Assert.False(options.NoOpen);
        Assert.Equal(8080, options.Port);
    }

    [Fact]
    public void Every_option_can_be_set()
    {
        var options = CommandLine.Parse([
            "--zone", "z.json", "--gps", "g.json", "--accelerometer", "a.csv", "--output", "out.json",
            "--level1-distance-m", "1500", "--level2-distance-m", "400", "--threshold", "-3",
            "--window-ms", "0", "--refractory-ms", "1000", "--no-open", "--port", "9000"]);

        Assert.Equal("a.csv", options.Accelerometer);
        Assert.Equal("out.json", options.Output);
        Assert.Equal(1500, options.Level1DistanceMeters);
        Assert.Equal(400, options.Level2DistanceMeters);
        Assert.Equal(-3m, options.ThresholdMps2);
        Assert.Equal(0, options.WindowMs);
        Assert.Equal(1000, options.RefractoryMs);
        Assert.True(options.NoOpen);
        Assert.Equal(9000, options.Port);
    }

    [Theory]
    [InlineData(new[] { "--gps", "g.json" }, "option --zone obligatoire")]
    [InlineData(new[] { "--zone", "z.json" }, "option --gps obligatoire")]
    [InlineData(new[] { "--zone", "z.json", "--gps", "g.json", "--speed" }, "option inconnue : --speed")]
    [InlineData(new[] { "--zone" }, "valeur attendue après --zone")]
    [InlineData(new[] { "--zone", "z.json", "--gps", "g.json", "--level2-distance-m", "2000" }, "--level2-distance-m doit être inférieure à --level1-distance-m (2000)")]
    [InlineData(new[] { "--zone", "z.json", "--gps", "g.json", "--level2-distance-m", "0" }, "--level2-distance-m : un nombre strictement positif est attendu")]
    [InlineData(new[] { "--zone", "z.json", "--gps", "g.json", "--threshold", "1" }, "--threshold : un nombre strictement négatif est attendu")]
    [InlineData(new[] { "--zone", "z.json", "--gps", "g.json", "--window-ms", "-1" }, "--window-ms : un entier positif ou nul est attendu")]
    [InlineData(new[] { "--zone", "z.json", "--gps", "g.json", "--port", "70000" }, "--port : un entier entre 1 et 65535 est attendu")]
    [InlineData(new[] { "--zone", "z.json", "--gps", "g.json", "--threshold", "abc" }, "--threshold : un nombre strictement négatif est attendu")]
    public void A_bad_command_line_is_refused(string[] arguments, string message)
    {
        var error = Assert.Throws<CommandLineException>(() => CommandLine.Parse(arguments));

        Assert.Equal(message, error.Message);
    }
}
