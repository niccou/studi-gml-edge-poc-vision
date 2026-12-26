using System.Text.Json.Serialization;

namespace GmlEdge.Replay;

/// <summary>Replay file, format version 1 (contracts/replay-format.md, data-model.md § Fichier de rejeu).</summary>
internal sealed record ReplayFile(
    int FormatVersion,
    EngineVersion Engine,
    ReplayParameters Parameters,
    ReplayZone Zone,
    IReadOnlyList<ReplayPoint> Points,
    IReadOnlyList<ReplayBraking> Brakings,
    ReplaySummary Summary)
{
    /// <summary>Only version this exporter writes and the page accepts.</summary>
    public const int CurrentFormatVersion = 1;
}

/// <summary>Engine copy used to compute the decisions (engine/VERSION.md).</summary>
internal sealed record EngineVersion(string Tag, string Commit);

/// <summary>Settings given to the engine (data-model.md § Fichier de rejeu.parameters).</summary>
internal sealed record ReplayParameters(
    double Level1WarnDistanceMeters,
    double Level2WarnDistanceMeters,
    decimal BrakingThresholdMps2,
    int SmoothingWindowMs,
    int RefractoryPeriodMs);

/// <summary>Zone as given to the engine, each vertex as [latitude, longitude] (data-model.md § Zone (dans le fichier de rejeu)).</summary>
internal sealed record ReplayZone(string Name, IReadOnlyList<double[]> Vertices, bool ClosedAutomatically);

/// <summary>One point of the trace with the engine decisions (data-model.md § Point de rejeu).</summary>
internal sealed record ReplayPoint(
    int Rank,
    string? Id,
    string? Time,
    double T,
    double Lat,
    double Lon,
    double? SpeedKmh,
    string ZfeState,
    string ZoneEvent,
    double DistanceToEdgeMeters,
    int AlertLevel,
    bool HarshBraking);

/// <summary>
/// Harsh braking found by the engine; PointRank is the closest point in time, or null when it cannot be placed
/// (data-model.md § Freinage violent).
/// </summary>
internal sealed record ReplayBraking(string Timestamp, decimal AccelerationYMps2, int? PointRank);

/// <summary>Summary of the trip; Accelerometer is « present » or « absent » (data-model.md § Résumé).</summary>
internal sealed record ReplaySummary(
    int PointCount,
    double DurationSeconds,
    PointsByState PointsByState,
    int HarshBrakingCount,
    string Accelerometer,
    int UnplacedBrakingCount);

/// <summary>Number of points in each zone state (data-model.md § Résumé.pointsByState).</summary>
internal sealed record PointsByState(
    [property: JsonPropertyName("OUT")] int Out,
    [property: JsonPropertyName("APPROACH")] int Approach,
    [property: JsonPropertyName("IN")] int In);
