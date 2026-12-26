using System.Globalization;

namespace GmlEdge.Replay;

/// <summary>
/// Seconds of each point since the first one, and universal instants, null when the times have no date
/// (« HH:mm:ss ») (research.md R4, D3).
/// </summary>
internal sealed record TraceTimes(double[] Seconds, DateTimeOffset[]? Instants);

/// <summary>
/// Reads the « timestamp » texts of a trace: « HH:mm:ss » or ISO 8601 with an offset (data-model.md § Trace
/// GPS.timestamp → § Point de rejeu.t). The engine keeps them as text only.
/// </summary>
internal static class TraceTime
{
    private static readonly string[] IsoFormats =
    [
        "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFzzz",
        "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'",
    ];

    /// <summary>Converts the times, in file order. O(N).</summary>
    /// <exception cref="ReplayInputException">A time is missing, unreadable, of another format, or goes back.</exception>
    public static TraceTimes Parse(IReadOnlyList<string?> texts)
    {
        var seconds = new double[texts.Count];
        var instants = new DateTimeOffset[texts.Count];
        var hasDate = false;
        for (var index = 0; index < texts.Count; index++)
        {
            var rank = index + 1;
            var text = texts[index];
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new ReplayInputException($"point {rank} : heure absente");
            }

            var (value, withDate) = Read(text, rank);
            if (index == 0)
            {
                hasDate = withDate;
            }
            else if (withDate != hasDate)
            {
                throw new ReplayInputException($"point {rank} : format d'heure différent du premier point");
            }

            instants[index] = value;
            seconds[index] = (value - instants[0]).TotalSeconds;
            if (index > 0 && seconds[index] < seconds[index - 1])
            {
                throw new ReplayInputException($"point {rank} : heure qui recule");
            }
        }

        return new TraceTimes(seconds, hasDate ? instants : null);
    }

    private static (DateTimeOffset Value, bool WithDate) Read(string text, int rank)
    {
        if (TimeSpan.TryParseExact(text, @"hh\:mm\:ss", CultureInfo.InvariantCulture, out var clock))
        {
            return (DateTimeOffset.UnixEpoch + clock, false);
        }

        if (DateTimeOffset.TryParseExact(
                text, IsoFormats, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var instant))
        {
            return (instant.ToUniversalTime(), true);
        }

        throw new ReplayInputException($"point {rank} : heure illisible « {text} »");
    }
}
