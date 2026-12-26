using System.Text;

namespace GmlEdge.Replay.Tests;

public sealed class ReplayWriterTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("replay-writer-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void Writes_indented_utf8_json_with_unix_line_endings()
    {
        var path = Path.Combine(_folder, "replay.json");

        ReplayWriter.Write(Samples.Replay(), path);

        var bytes = File.ReadAllBytes(path);
        Assert.False(bytes.Take(3).SequenceEqual(Encoding.UTF8.GetPreamble()), "no byte order mark");
        var text = Encoding.UTF8.GetString(bytes);
        Assert.DoesNotContain("\r", text);
        Assert.Contains("\n  \"formatVersion\": 1,", text);
        Assert.Contains("\"zfeState\": \"APPROACH\"", text);
    }

    [Fact]
    public void Creates_the_missing_folder()
    {
        var path = Path.Combine(_folder, "sub", "replay.json");

        ReplayWriter.Write(Samples.Replay(), path);

        Assert.True(File.Exists(path));
    }

    [Fact]
    public void A_failed_write_leaves_the_existing_file_unchanged_and_no_temporary_file()
    {
        var path = Path.Combine(_folder, "replay.json");
        File.WriteAllText(path, "previous");
        var invalid = Samples.Replay() with { Points = [Samples.Point() with { DistanceToEdgeMeters = double.NaN }] };

        Assert.ThrowsAny<Exception>(() => ReplayWriter.Write(invalid, path));

        Assert.Equal("previous", File.ReadAllText(path));
        Assert.Equal([path], Directory.GetFiles(_folder));
    }
}
