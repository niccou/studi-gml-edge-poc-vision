using System.Text;
using System.Text.Json;

namespace GmlEdge.Replay;

/// <summary>Writes replay.json without ever leaving a partial file (research.md R7, FR-006).</summary>
internal static class ReplayWriter
{
    private static readonly JsonSerializerOptions Format = new()
    {
        WriteIndented = true,
        NewLine = "\n",
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    /// <summary>Serialises to a temporary file of the same folder, then renames it. O(size of the file).</summary>
    public static void Write(ReplayFile replay, string path)
    {
        var folder = Path.GetDirectoryName(Path.GetFullPath(path))!;
        Directory.CreateDirectory(folder);
        var temporary = Path.Combine(folder, $".{Path.GetFileName(path)}.{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = File.Create(temporary))
            {
                JsonSerializer.Serialize(stream, replay, Format);
                stream.Write(Encoding.UTF8.GetBytes("\n"));
            }

            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    /// <summary>Same text as the written file, for the tests and the console. O(size).</summary>
    public static string Serialize(ReplayFile replay) => JsonSerializer.Serialize(replay, Format);
}
