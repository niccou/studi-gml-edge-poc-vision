using System.Globalization;

namespace GmlEdge.Core.Generation;

/// <summary>Writes a GPS trace that crosses the Lyon zone once, from west to east (EN-02, FR-026, FR-028).</summary>
public static class GpsTraceGenerator
{
    private const double Latitude = 45.76;
    private const double WestLongitude = 4.70;
    private const double EastLongitude = 4.98;

    private static readonly TimeOnly FirstTime = new(8, 0);

    /// <summary>
    /// Writes the points one by one: one entry and one exit, whatever their number (EN-02, EN-10, FR-028). O(N)
    /// in time, O(1) in memory.
    /// </summary>
    /// <param name="json">Destination.</param>
    /// <param name="pointCount">Number of points, at least 10 so that one of them is in the zone.</param>
    public static void Write(TextWriter json, int pointCount)
    {
        json.Write("[\n");
        for (var index = 0; index < pointCount; index++)
        {
            var longitude = WestLongitude + (EastLongitude - WestLongitude) * index / (pointCount - 1);
            var time = FirstTime.Add(TimeSpan.FromSeconds(index));
            var separator = index < pointCount - 1 ? "," : string.Empty;
            json.Write(string.Create(
                CultureInfo.InvariantCulture,
                $"  {{ \"id\": {index + 1}, \"timestamp\": \"{time:HH:mm:ss}\", \"lat\": {Latitude:F4}, \"lon\": {longitude:F7} }}{separator}\n"));
        }

        json.Write("]\n");
    }
}
