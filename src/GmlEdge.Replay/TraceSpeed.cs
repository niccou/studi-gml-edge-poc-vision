using System.Text.Json;

namespace GmlEdge.Replay;

/// <summary>
/// Optional « speed » field of the trace, in m/s (D2, D6; data-model.md § Trace GPS.speed). The engine does not
/// read it, so the exporter reads it by rank from the same file; positions still come from the engine.
/// </summary>
internal static class TraceSpeed
{
    private const double KmhPerMps = 3.6;

    /// <summary>
    /// Speed in km/h of each point, in file order (data-model.md § Point de rejeu.speedKmh); null when the field
    /// is missing, not a number or negative. Never computed from the positions. O(size of the file).
    /// </summary>
    public static IReadOnlyList<double?> Read(string path)
    {
        using var document = JsonDocument.Parse(File.ReadAllBytes(path));
        return [.. document.RootElement.EnumerateArray().Select(Speed)];
    }

    private static double? Speed(JsonElement point) =>
        point.ValueKind == JsonValueKind.Object
        && point.TryGetProperty("speed", out var speed)
        && speed.ValueKind == JsonValueKind.Number
        && speed.TryGetDouble(out var metersPerSecond)
        && double.IsFinite(metersPerSecond)
        && metersPerSecond >= 0
            ? metersPerSecond * KmhPerMps
            : null;
}
