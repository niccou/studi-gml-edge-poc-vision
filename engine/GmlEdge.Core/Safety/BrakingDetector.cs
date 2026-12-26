namespace GmlEdge.Core.Safety;

/// <summary>
/// Finds the harsh brakings hidden in the noise: moving average, then threshold, then refractory period
/// (EN-04, EN-08, EN-12, FR-007, FR-008, FR-009).
/// </summary>
/// <param name="parameters">Threshold, window and refractory period.</param>
public sealed class BrakingDetector(SafetyParameters parameters)
{
    private const long MicrosecondsPerMillisecond = 1_000;

    private readonly MovingAverage _average = new(parameters.SmoothingWindowMs * MicrosecondsPerMillisecond);
    private readonly long _refractoryPeriod = parameters.RefractoryPeriodMs * MicrosecondsPerMillisecond;
    private readonly List<BrakingEvent> _events = [];
    private BrakingEvent? _current;
    private long? _lastStart;
    private bool _wasUnderThreshold;

    /// <summary>Filtered acceleration of the last measure, in m/s² (EN-08, FR-007).</summary>
    public decimal FilteredAcceleration { get; private set; }

    /// <summary>True once the queue of the moving average has been full (EN-09, FR-019).</summary>
    public bool HasForgottenMeasures => _average.HasForgottenMeasures;

    /// <summary>
    /// Handles a measure (EN-04, EN-11, EN-12, FR-008, FR-009). O(1) amortised; memory O(number of brakings).
    /// </summary>
    /// <returns>True when a new harsh braking starts, so that it can be displayed at once (FR-023).</returns>
    public bool Add(AccelerometerMeasure measure)
    {
        FilteredAcceleration = _average.Add(measure.TimestampMicroseconds, measure.Y);

        var isUnderThreshold = FilteredAcceleration < parameters.ThresholdMps2;
        var crossesThreshold = isUnderThreshold && !_wasUnderThreshold;
        _wasUnderThreshold = isUnderThreshold;

        var isRefractoryPeriodOver = _lastStart is not { } lastStart
            || measure.TimestampMicroseconds - lastStart >= _refractoryPeriod;

        if (crossesThreshold && isRefractoryPeriodOver)
        {
            RecordCurrent();
            _current = new BrakingEvent(measure.TimestampMicroseconds, FilteredAcceleration);
            _lastStart = measure.TimestampMicroseconds;
            return true;
        }

        if (_current is not null)
        {
            UpdateCurrent(_current, isOver: !isUnderThreshold && isRefractoryPeriodOver);
        }

        return false;
    }

    /// <summary>
    /// Ends the detection and returns all the brakings, even one still going on at the end of the file (EN-08,
    /// FR-023). O(1).
    /// </summary>
    public IReadOnlyList<BrakingEvent> Complete()
    {
        RecordCurrent();
        return _events;
    }

    private void UpdateCurrent(BrakingEvent current, bool isOver)
    {
        if (FilteredAcceleration < current.LowestAcceleration)
        {
            _current = current with { LowestAcceleration = FilteredAcceleration };
        }

        if (isOver)
        {
            RecordCurrent();
        }
    }

    private void RecordCurrent()
    {
        if (_current is not null)
        {
            _events.Add(_current);
            _current = null;
        }
    }
}
