using System.Globalization;

namespace GmlEdge.Core.Generation;

/// <summary>
/// Writes a noisy accelerometer file whose number of harsh brakings is known (EN-08, FR-026, FR-027). The file
/// is cut into as many slices as brakings; each slice holds one braking, then one isolated spike (a pothole)
/// that only the moving average can tell apart.
/// </summary>
/// <param name="measureCount">Number of rows, at least 10 seconds per braking.</param>
/// <param name="hz">Measures per second, at least 20.</param>
/// <param name="brakings">Number of harsh brakings.</param>
/// <param name="seed">The same seed gives the same file.</param>
public sealed class AccelerometerGenerator(long measureCount, int hz, int brakings, int seed)
{
    private const long FirstTimestampSeconds = 1_678_880_000;
    private const decimal MicrosecondsPerSecond = 1_000_000m;
    private const int FirstSpikeSecond = 6;

    // Accelerations are drawn in hundredths of m/s², the precision of the reference file.
    private const int Noise = 30;
    private const int Gravity = 981;
    private static readonly (int Lowest, int Highest) BrakingLevel = (-670, -430);
    private static readonly (int Lowest, int Highest) SpikeLevel = (-800, -400);

    private readonly Random _random = new(seed);

    /// <summary>Writes the header and the rows, one by one (EN-08, EN-10, FR-026). O(N) in time, O(1) in memory.</summary>
    public void Write(TextWriter csv)
    {
        csv.Write("timestamp,acc_x,acc_y,acc_z\n");
        if (brakings == 0)
        {
            WriteNoise(csv, 0, measureCount);
            return;
        }

        var sliceLength = measureCount / brakings;
        for (var slice = 0; slice < brakings; slice++)
        {
            WriteSlice(csv, slice * sliceLength, sliceLength);
        }

        WriteNoise(csv, brakings * sliceLength, measureCount);
    }

    private void WriteSlice(TextWriter csv, long start, long length)
    {
        var brakingStart = start + hz + _random.Next(hz);
        var brakingEnd = brakingStart + _random.Next(hz, 2 * hz + 1);
        var spike = start + _random.NextInt64(FirstSpikeSecond * hz, length - hz);
        var level = Draw(BrakingLevel);

        WriteNoise(csv, start, brakingStart);
        for (var index = brakingStart; index < brakingEnd; index++)
        {
            WriteRow(csv, index, level + DrawNoise());
        }

        WriteNoise(csv, brakingEnd, spike);
        WriteRow(csv, spike, Draw(SpikeLevel));
        WriteNoise(csv, spike + 1, start + length);
    }

    private void WriteNoise(TextWriter csv, long start, long end)
    {
        for (var index = start; index < end; index++)
        {
            WriteRow(csv, index, DrawNoise());
        }
    }

    private void WriteRow(TextWriter csv, long index, int y)
    {
        var timestamp = FirstTimestampSeconds + decimal.Floor(index * MicrosecondsPerSecond / hz) / MicrosecondsPerSecond;
        csv.Write(string.Create(
            CultureInfo.InvariantCulture,
            $"{timestamp:0.######},{DrawNoise() / 100m:F2},{y / 100m:F2},{(Gravity + DrawNoise()) / 100m:F2}\n"));
    }

    private int DrawNoise() => Draw((-Noise, Noise));

    private int Draw((int Lowest, int Highest) range) => _random.Next(range.Lowest, range.Highest + 1);
}
