using System.Globalization;
using GmlEdge.Core.Safety;

namespace GmlEdge.Core.Input;

/// <summary>Reads accelerometer_data.csv line by line (EN-03, EN-10, FR-006, FR-020).</summary>
public static class AccelerometerReader
{
    private const char ByteOrderMark = '\uFEFF';
    private const decimal MaximumAcceleration = 200m;
    private const decimal MicrosecondsPerSecond = 1_000_000m;

    private static readonly string[] ExpectedColumns = ["timestamp", "acc_x", "acc_y", "acc_z"];
    private static readonly decimal FirstSecond = DateTimeOffset.MinValue.ToUnixTimeSeconds();
    private static readonly decimal EndSecond = DateTimeOffset.MaxValue.ToUnixTimeSeconds() + 1m;

    /// <summary>
    /// Returns the rows one by one, without loading the file; an invalid row is reported and the reading goes
    /// on (EN-09, FR-019). Blank lines are skipped. O(N) in time, O(1) in memory.
    /// </summary>
    /// <exception cref="UnusableInputException">
    /// The header is different, or the end is reached without any valid row.
    /// </exception>
    public static IEnumerable<AccelerometerReading> Read(TextReader csv)
    {
        CheckHeader(csv.ReadLine());

        long? lastTimestamp = null;
        for (long lineNumber = 2; csv.ReadLine() is { } line; lineNumber++)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            if (TryParse(line, lastTimestamp, out var measure, out var error))
            {
                lastTimestamp = measure.TimestampMicroseconds;
                yield return new AccelerometerReading(lineNumber, measure, null);
            }
            else
            {
                yield return new AccelerometerReading(lineNumber, null, error);
            }
        }

        if (lastTimestamp is null)
        {
            throw new UnusableInputException("aucune ligne valide");
        }
    }

    private static void CheckHeader(string? header)
    {
        var columns = header?.TrimStart(ByteOrderMark).Split(',', StringSplitOptions.TrimEntries) ?? [];
        if (!columns.SequenceEqual(ExpectedColumns, StringComparer.OrdinalIgnoreCase))
        {
            throw new UnusableInputException($"en-tête « {string.Join(',', ExpectedColumns)} » attendu en première ligne");
        }
    }

    private static bool TryParse(string line, long? lastTimestamp, out AccelerometerMeasure measure, out string? error)
    {
        measure = default;
        var values = line.Split(',');
        if (values.Length != ExpectedColumns.Length)
        {
            error = $"{ExpectedColumns.Length} colonnes attendues, {values.Length} trouvée(s)";
            return false;
        }

        if (!TryParseNumber(values[0], out var seconds)
            || !TryParseNumber(values[1], out var x)
            || !TryParseNumber(values[2], out var y)
            || !TryParseNumber(values[3], out var z))
        {
            error = "valeur non numérique";
            return false;
        }

        if (seconds < FirstSecond || seconds >= EndSecond)
        {
            error = "horodatage hors des dates représentables";
            return false;
        }

        if (!IsPlausible(x) || !IsPlausible(y) || !IsPlausible(z))
        {
            error = $"accélération hors de ±{MaximumAcceleration} m/s²";
            return false;
        }

        measure = new AccelerometerMeasure((long)decimal.Floor(seconds * MicrosecondsPerSecond), x, y, z);
        error = measure.TimestampMicroseconds < lastTimestamp ? "horodatage qui recule" : null;
        return error is null;
    }

    // Invariant culture: on a French Windows, the comma would otherwise be the decimal separator.
    private static bool TryParseNumber(string text, out decimal value) =>
        decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);

    private static bool IsPlausible(decimal acceleration) => Math.Abs(acceleration) <= MaximumAcceleration;
}
