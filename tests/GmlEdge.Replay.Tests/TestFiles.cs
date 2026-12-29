namespace GmlEdge.Replay.Tests;

/// Paths of the data files copied next to the test assembly.
internal static class TestFiles
{
    public static string Data(string relative) => Path.Combine(AppContext.BaseDirectory, "data", relative);

    public static string TestData(string relative) => Path.Combine(AppContext.BaseDirectory, "testdata", relative);

    public static ExporterOptions Lyon(bool withAccelerometer = true)
    {
        List<string> arguments = ["--zone", Data("lyon/lyon_polygon.json"), "--gps", Data("lyon/truck_gps.json"), "--no-open"];
        if (withAccelerometer)
        {
            arguments.AddRange(["--accelerometer", Data("lyon/accelerometer_data.csv")]);
        }

        return CommandLine.Parse(arguments);
    }

    public static ExporterOptions LyonSimulated() => CommandLine.Parse(
        ["--zone", Data("lyon/lyon_polygon.json"), "--gps", Data("lyon-simule/truck_gps_1hz_simule.json"), "--no-open"]);

    public static ExporterOptions LyonRealZone() => CommandLine.Parse(
        ["--zone", Data("lyon-reel/zfe-lyon.json"), "--gps", Data("lyon-simule/truck_gps_1hz_simule.json"), "--no-open"]);
}
