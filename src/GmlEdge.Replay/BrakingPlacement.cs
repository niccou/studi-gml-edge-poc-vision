namespace GmlEdge.Replay;

/// <summary>
/// Places a harsh braking on the closest GPS point in time (D3, FR-003c; data-model.md § Freinage violent.pointRank).
/// Only when every point has a full date-time and the braking falls within the trace.
/// </summary>
internal static class BrakingPlacement
{
    /// <summary>Rank of the closest point, ties going to the earlier one; null when it cannot be placed. O(log N).</summary>
    /// <param name="startMicroseconds">Unix time of the braking, as given by the engine.</param>
    /// <param name="instants">Universal instants of the points, or null when the trace has no dates.</param>
    public static int? Place(long startMicroseconds, IReadOnlyList<DateTimeOffset>? instants)
    {
        if (instants is null || instants.Count == 0)
        {
            return null;
        }

        var braking = DateTimeOffset.UnixEpoch.AddTicks(startMicroseconds * TimeSpan.TicksPerMicrosecond);
        if (braking < instants[0] || braking > instants[^1])
        {
            return null;
        }

        var (low, high) = (0, instants.Count - 1);
        while (high - low > 1)
        {
            var middle = (low + high) / 2;
            (low, high) = instants[middle] <= braking ? (middle, high) : (low, middle);
        }

        var closest = braking - instants[low] <= instants[high] - braking ? low : high;
        return closest + 1;
    }
}
