namespace GmlEdge.Core.Safety;

/// <summary>Score of the day, to be shown to the insurer (EN-05, FR-012, FR-013, FR-014).</summary>
/// <param name="FirstTimestampMicroseconds">Unix time of the first valid measure.</param>
/// <param name="DistanceKm">Distance, or null when it is unknown.</param>
/// <param name="Events">Harsh brakings, in order.</param>
/// <param name="Parameters">Settings used for the detection.</param>
/// <param name="RowsRead">Data rows read, valid or not.</param>
/// <param name="RowsIgnored">Invalid data rows.</param>
public sealed record DailyScore(
    long FirstTimestampMicroseconds,
    double? DistanceKm,
    IReadOnlyList<BrakingEvent> Events,
    SafetyParameters Parameters,
    long RowsRead,
    long RowsIgnored)
{
    /// <summary>Under this distance, one braking would give an absurdly high score (EN-05, FR-013).</summary>
    public const double MinimumScoredDistanceKm = 1;

    private const double ReferenceDistanceKm = 100;

    /// <summary>Day of the first measure, in universal time (EN-05, FR-014). O(1).</summary>
    public DateOnly Date => DateOnly.FromDateTime(UnixTime.ToUtc(FirstTimestampMicroseconds));

    /// <summary>Number of harsh brakings (EN-05, FR-014). O(1).</summary>
    public int HarshBrakingCount => Events.Count;

    /// <summary>True when the distance is known but does not allow a score (EN-05, FR-013). O(1).</summary>
    public bool IsDistanceTooShort => DistanceKm < MinimumScoredDistanceKm;

    /// <summary>
    /// Harsh brakings for 100 km; the lower, the safer. Null when the distance is unknown or too short (EN-05,
    /// FR-012, FR-013). O(1).
    /// </summary>
    public double? HarshBrakingPer100Km =>
        DistanceKm >= MinimumScoredDistanceKm ? HarshBrakingCount / DistanceKm * ReferenceDistanceKm : null;
}
