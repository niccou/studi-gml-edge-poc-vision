using GmlEdge.Core.Geo;
using GmlEdge.Core.Input;
using GmlEdge.Core.Safety;
using GmlEdge.Core.Zfe;

namespace GmlEdge.Replay;

/// <summary>
/// Calls the frozen engine and gathers its decisions into a replay file (FR-002, FR-003, FR-004). No business rule
/// is computed here (principle II): states, events, distances and brakings all come from GmlEdge.Core.
/// </summary>
internal static class ReplayBuilder
{
    private const int MinimumPoints = 2;

    /// <summary>Reads the inputs and runs the engine. O(N × V) near the zone, O(N) far from it.</summary>
    /// <exception cref="InputFileException">An input file is missing or unusable.</exception>
    public static async Task<ReplayFile> BuildAsync(ExporterOptions options, CancellationToken cancellationToken = default)
    {
        var zoneReading = await ReadZoneAsync(options.Zone, cancellationToken);
        var gpsPoints = await ReadTraceAsync(options.Gps, cancellationToken);
        var times = Guard(options.Gps, () => TraceTime.Parse([.. gpsPoints.Select(point => point.Time)]));
        // The engine has already read the file whole, with every point valid: rank i is element i.
        var speeds = TraceSpeed.Read(options.Gps);
        if (speeds.Count != gpsPoints.Count)
        {
            throw new InputFileException(options.Gps, "nombre de points différent de celui lu par le moteur");
        }
        var brakings = options.Accelerometer is { } accelerometer
            ? DetectBrakings(accelerometer, options)
            : null;

        // D1: two engine monitors, each with its own approach distance; the 500 m one gives the zone state.
        var zone = new Zone(zoneReading.Vertices);
        var level1 = new ZoneMonitor(zone, options.Level1DistanceMeters);
        var level2 = new ZoneMonitor(zone, options.Level2DistanceMeters);

        var placed = (brakings ?? [])
            .Select(braking => (Braking: braking, Rank: BrakingPlacement.Place(braking.StartMicroseconds, times.Instants)))
            .ToList();
        var brakingRanks = placed.Where(item => item.Rank is not null).Select(item => item.Rank!.Value).ToHashSet();

        var points = new List<ReplayPoint>(gpsPoints.Count);
        for (var index = 0; index < gpsPoints.Count; index++)
        {
            var gps = gpsPoints[index];
            level1.Update(gps.Position);
            var zoneEvent = level2.Update(gps.Position);
            points.Add(new ReplayPoint(
                Rank: index + 1,
                Id: gps.Id,
                Time: gps.Time,
                T: times.Seconds[index],
                Lat: gps.Position.Latitude,
                Lon: gps.Position.Longitude,
                SpeedKmh: speeds[index],
                ZfeState: StateName(level2.State),
                ZoneEvent: EventName(zoneEvent),
                DistanceToEdgeMeters: level2.DistanceToEdgeMeters(gps.Position),
                AlertLevel: AlertLevel(level1.State, level2.State),
                HarshBraking: brakingRanks.Contains(index + 1)));
        }

        var replayBrakings = placed
            .Select(item => new ReplayBraking(UnixTime.Format(item.Braking.StartMicroseconds), item.Braking.LowestAcceleration, item.Rank))
            .ToList();

        return new ReplayFile(
            FormatVersion: ReplayFile.CurrentFormatVersion,
            Engine: EngineInfo.Version,
            Parameters: new ReplayParameters(
                options.Level1DistanceMeters, options.Level2DistanceMeters, options.ThresholdMps2, options.WindowMs, options.RefractoryMs),
            Zone: new ReplayZone(
                Path.GetFileNameWithoutExtension(options.Zone),
                [.. zoneReading.Vertices.Select(vertex => new[] { vertex.Latitude, vertex.Longitude })],
                zoneReading.WasClosedAutomatically),
            Points: points,
            Brakings: replayBrakings,
            Summary: new ReplaySummary(
                PointCount: points.Count,
                DurationSeconds: points[^1].T,
                PointsByState: new PointsByState(
                    points.Count(point => point.ZfeState == "OUT"),
                    points.Count(point => point.ZfeState == "APPROACH"),
                    points.Count(point => point.ZfeState == "IN")),
                HarshBrakingCount: replayBrakings.Count,
                Accelerometer: brakings is null ? "absent" : "present",
                UnplacedBrakingCount: replayBrakings.Count(braking => braking.PointRank is null)));
    }

    // Level 3 inside, 2 approaching at the level 2 distance, 1 approaching at the level 1 distance only, 0 otherwise.
    private static int AlertLevel(ZoneState level1, ZoneState level2) => (level1, level2) switch
    {
        (_, ZoneState.Inside) => 3,
        (_, ZoneState.Approaching) => 2,
        (ZoneState.Approaching, _) => 1,
        _ => 0,
    };

    private static string StateName(ZoneState state) => state switch
    {
        ZoneState.Inside => "IN",
        ZoneState.Approaching => "APPROACH",
        _ => "OUT",
    };

    private static string EventName(ZoneEvent zoneEvent) => zoneEvent switch
    {
        ZoneEvent.Approach => "APPROACH",
        ZoneEvent.Entry => "ENTRY",
        ZoneEvent.Exit => "EXIT",
        _ => "NONE",
    };

    private static async Task<ZoneReading> ReadZoneAsync(string path, CancellationToken cancellationToken)
    {
        await using var stream = Open(path);
        try
        {
            return await ZoneReader.ReadAsync(stream, cancellationToken);
        }
        catch (UnusableInputException exception)
        {
            throw new InputFileException(path, exception.Message, exception);
        }
    }

    private static async Task<List<GpsPoint>> ReadTraceAsync(string path, CancellationToken cancellationToken)
    {
        await using var stream = Open(path);
        var points = new List<GpsPoint>();
        try
        {
            await foreach (var reading in GpsTraceReader.ReadAsync(stream, cancellationToken))
            {
                // The engine skips an invalid point; the replay stops on it so that no position is invented.
                points.Add(reading.Point
                    ?? throw new InputFileException(path, $"point {reading.Rank} invalide : {reading.Error}"));
            }
        }
        catch (UnusableInputException exception)
        {
            throw new InputFileException(path, exception.Message, exception);
        }

        return points.Count >= MinimumPoints
            ? points
            : throw new InputFileException(path, $"au moins {MinimumPoints} points sont nécessaires");
    }

    private static IReadOnlyList<BrakingEvent> DetectBrakings(string path, ExporterOptions options)
    {
        if (!File.Exists(path))
        {
            throw new InputFileException(path, "fichier introuvable");
        }

        var detector = new BrakingDetector(new SafetyParameters(options.ThresholdMps2, options.WindowMs, options.RefractoryMs));
        using var reader = File.OpenText(path);
        Guard(path, () =>
        {
            foreach (var reading in AccelerometerReader.Read(reader))
            {
                if (reading.Measure is { } measure)
                {
                    detector.Add(measure);
                }
            }

            return true;
        });
        return detector.Complete();
    }

    private static FileStream Open(string path) =>
        File.Exists(path) ? File.OpenRead(path) : throw new InputFileException(path, "fichier introuvable");

    private static T Guard<T>(string path, Func<T> action)
    {
        try
        {
            return action();
        }
        catch (Exception exception) when (exception is UnusableInputException or ReplayInputException)
        {
            throw new InputFileException(path, exception.Message, exception);
        }
    }
}
