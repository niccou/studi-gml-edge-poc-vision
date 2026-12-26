using System.Globalization;

namespace GmlEdge.Core.Safety;

/// <summary>Converts the accelerometer timestamps to universal time (EN-03, FR-014).</summary>
public static class UnixTime
{
    /// <summary>Converts Unix microseconds to a UTC date (EN-03, FR-014). O(1).</summary>
    public static DateTime ToUtc(long microseconds) =>
        DateTime.UnixEpoch.AddTicks(microseconds * TimeSpan.TicksPerMicrosecond);

    /// <summary>Writes an instant like « 2023-03-15T11:33:25.01Z », to the millisecond (EN-05, FR-014). O(1).</summary>
    public static string Format(long microseconds) =>
        ToUtc(microseconds).ToString("yyyy-MM-dd'T'HH:mm:ss.FFF'Z'", CultureInfo.InvariantCulture);
}
