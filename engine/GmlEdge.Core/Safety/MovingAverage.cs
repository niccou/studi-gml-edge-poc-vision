namespace GmlEdge.Core.Safety;

/// <summary>
/// Average of the last measures over a time window, which removes the noise (EN-04, FR-007). The sum is a
/// <see cref="decimal"/>: it stays exact however many measures are added and removed.
/// </summary>
/// <param name="windowMicroseconds">Length of the window; 0 keeps only the current measure.</param>
public sealed class MovingAverage(long windowMicroseconds)
{
    /// <summary>
    /// Maximum number of measures kept (EN-10, FR-020). Equal timestamps never leave the window, so the queue
    /// would otherwise grow without limit.
    /// </summary>
    public const int Capacity = 10_000;

    private readonly (long Timestamp, decimal Value)[] _measures = new (long, decimal)[Capacity];
    private int _oldest;
    private int _count;
    private decimal _sum;

    /// <summary>True once a measure has been removed too early because the queue was full (EN-09, FR-019).</summary>
    public bool HasForgottenMeasures { get; private set; }

    /// <summary>
    /// Adds a measure and returns the average of the window, current measure included (EN-04, EN-11, FR-007).
    /// O(1) amortised: each measure enters and leaves the queue once.
    /// </summary>
    /// <param name="timestampMicroseconds">Instant, never earlier than the previous one.</param>
    /// <param name="value">Raw value.</param>
    public decimal Add(long timestampMicroseconds, decimal value)
    {
        while (_count > 0 && _measures[_oldest].Timestamp <= timestampMicroseconds - windowMicroseconds)
        {
            RemoveOldest();
        }

        if (_count == Capacity)
        {
            RemoveOldest();
            HasForgottenMeasures = true;
        }

        _measures[(_oldest + _count) % Capacity] = (timestampMicroseconds, value);
        _count++;
        _sum += value;
        return _sum / _count;
    }

    private void RemoveOldest()
    {
        _sum -= _measures[_oldest].Value;
        _oldest = (_oldest + 1) % Capacity;
        _count--;
    }
}
