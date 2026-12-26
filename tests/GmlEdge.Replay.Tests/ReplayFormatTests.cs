using System.Text.Json;
using System.Text.RegularExpressions;

namespace GmlEdge.Replay.Tests;

/// contracts/replay-format.md § Règles.
public partial class ReplayFormatTests
{
    private static async Task<JsonElement> LyonJsonAsync()
    {
        var replay = await ReplayBuilder.BuildAsync(TestFiles.Lyon());
        return JsonDocument.Parse(ReplayWriter.Serialize(replay)).RootElement;
    }

    [Fact]
    public async Task Format_version_and_engine_come_from_the_frozen_copy()
    {
        var json = await LyonJsonAsync();
        var version = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "engine", "VERSION.md"));

        Assert.Equal(1, json.GetProperty("formatVersion").GetInt32());
        Assert.Equal("v1.0-remise", json.GetProperty("engine").GetProperty("tag").GetString());
        var commit = json.GetProperty("engine").GetProperty("commit").GetString()!;
        Assert.Matches(Sha(), commit);
        Assert.Contains(commit, version);
    }

    [Fact]
    public async Task Zone_vertices_are_latitude_longitude_pairs()
    {
        var zone = (await LyonJsonAsync()).GetProperty("zone");

        Assert.Equal("lyon_polygon", zone.GetProperty("name").GetString());
        Assert.False(zone.GetProperty("closedAutomatically").GetBoolean());
        var first = zone.GetProperty("vertices")[0];
        Assert.Equal([45.78, 4.8], first.EnumerateArray().Select(value => value.GetDouble()));
    }

    [Fact]
    public async Task Times_start_at_zero_and_never_go_back()
    {
        var times = (await LyonJsonAsync()).GetProperty("points").EnumerateArray()
            .Select(point => point.GetProperty("t").GetDouble()).ToList();

        Assert.Equal([0, 10, 20, 30, 40], times);
    }

    [Fact]
    public async Task Every_point_has_the_contract_fields_and_allowed_values()
    {
        foreach (var point in (await LyonJsonAsync()).GetProperty("points").EnumerateArray())
        {
            Assert.Equal(
                ["rank", "id", "time", "t", "lat", "lon", "speedKmh", "zfeState", "zoneEvent", "distanceToEdgeMeters", "alertLevel", "harshBraking"],
                point.EnumerateObject().Select(property => property.Name));
            Assert.Contains(point.GetProperty("zfeState").GetString(), new[] { "OUT", "APPROACH", "IN" });
            Assert.Contains(point.GetProperty("zoneEvent").GetString(), new[] { "NONE", "APPROACH", "ENTRY", "EXIT" });
            Assert.InRange(point.GetProperty("alertLevel").GetInt32(), 0, 3);
            Assert.True(point.GetProperty("distanceToEdgeMeters").GetDouble() >= 0);
        }
    }

    [Fact]
    public async Task Summary_uses_the_contract_names()
    {
        var summary = (await LyonJsonAsync()).GetProperty("summary");

        Assert.Equal(
            ["pointCount", "durationSeconds", "pointsByState", "harshBrakingCount", "accelerometer", "unplacedBrakingCount"],
            summary.EnumerateObject().Select(property => property.Name));
        Assert.Equal(["OUT", "APPROACH", "IN"], summary.GetProperty("pointsByState").EnumerateObject().Select(property => property.Name));
    }

    [GeneratedRegex("^[0-9a-f]{40}$")]
    private static partial Regex Sha();
}
