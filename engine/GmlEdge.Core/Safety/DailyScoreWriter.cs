using System.Globalization;
using System.Text.Json;

namespace GmlEdge.Core.Safety;

/// <summary>Writes daily_score.json (EN-05, FR-014).</summary>
public static class DailyScoreWriter
{
    private const int Decimals = 2;

    private static readonly JsonWriterOptions Format = new() { Indented = true, NewLine = "\n" };

    /// <summary>
    /// Writes the score, with rounded values and null for what is unknown (EN-05, FR-013, FR-014). O(number of
    /// brakings).
    /// </summary>
    /// <param name="score">Score to write.</param>
    /// <param name="output">Destination; it stays open.</param>
    public static void Write(DailyScore score, Stream output)
    {
        using var json = new Utf8JsonWriter(output, Format);
        json.WriteStartObject();
        json.WriteString("date", score.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        WriteRounded(json, "distanceKm", score.DistanceKm);
        json.WriteNumber("harshBrakingCount", score.HarshBrakingCount);
        WriteRounded(json, "harshBrakingPer100Km", score.HarshBrakingPer100Km);
        WriteParameters(json, score.Parameters);
        json.WriteNumber("rowsRead", score.RowsRead);
        json.WriteNumber("rowsIgnored", score.RowsIgnored);
        WriteEvents(json, score.Events);
        json.WriteEndObject();
    }

    private static void WriteParameters(Utf8JsonWriter json, SafetyParameters parameters)
    {
        json.WriteStartObject("parameters");
        json.WriteNumber("thresholdMps2", parameters.ThresholdMps2);
        json.WriteNumber("smoothingWindowMs", parameters.SmoothingWindowMs);
        json.WriteNumber("refractoryPeriodMs", parameters.RefractoryPeriodMs);
        json.WriteEndObject();
    }

    private static void WriteEvents(Utf8JsonWriter json, IReadOnlyList<BrakingEvent> events)
    {
        json.WriteStartArray("harshBrakingEvents");
        foreach (var braking in events)
        {
            json.WriteStartObject();
            json.WriteString("timestamp", UnixTime.Format(braking.StartMicroseconds));
            json.WriteNumber("accelerationYMps2", Round(braking.LowestAcceleration));
            json.WriteEndObject();
        }

        json.WriteEndArray();
    }

    private static void WriteRounded(Utf8JsonWriter json, string name, double? value)
    {
        if (value is { } known)
        {
            // Through decimal: 1.005 is slightly less than 1.005 as a double and would be rounded down.
            json.WriteNumber(name, Round((decimal)known));
        }
        else
        {
            json.WriteNull(name);
        }
    }

    private static decimal Round(decimal value) => Math.Round(value, Decimals, MidpointRounding.AwayFromZero);
}
