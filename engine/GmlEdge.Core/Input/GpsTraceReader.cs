using System.Runtime.CompilerServices;
using System.Text.Json;

namespace GmlEdge.Core.Input;

/// <summary>Reads a GPS trace as a stream (EN-02, EN-10, FR-020).</summary>
public static class GpsTraceReader
{
    /// <summary>
    /// Returns the points one by one, without loading the file; an invalid point is reported and the reading
    /// goes on (EN-09, FR-019). O(N) in time, O(1) in memory.
    /// </summary>
    /// <exception cref="UnusableInputException">
    /// The file is empty or corrupted. The points located before the corruption have already been returned.
    /// </exception>
    public static async IAsyncEnumerable<GpsReading> ReadAsync(
        Stream json,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var rank = 0;
        await foreach (var element in JsonPositions.ReadArrayAsync(json, cancellationToken))
        {
            rank++;
            yield return JsonPositions.TryRead(element, out var position, out var error)
                ? new GpsReading(rank, new GpsPoint(position, ReadLabel(element, "id"), ReadLabel(element, "timestamp")), null)
                : new GpsReading(rank, null, error);
        }
    }

    private static string? ReadLabel(JsonElement element, string name)
    {
        if (!JsonPositions.TryGetProperty(element, name, out var property))
        {
            return null;
        }

        return property.ValueKind switch
        {
            JsonValueKind.String => ReadText(property),
            JsonValueKind.Number => property.GetRawText(),
            _ => null,
        };
    }

    private static string? ReadText(JsonElement property)
    {
        try
        {
            return property.GetString();
        }
        catch (InvalidOperationException)
        {
            // Same case as in JsonPositions.TryGetProperty; a label is optional.
            return null;
        }
    }
}
