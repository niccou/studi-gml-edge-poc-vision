// Convertit un export CSV de l'application Sensor Logger (Android) vers les fichiers d'entrée de GmlEdge.
// Usage : dotnet run convertir.cs -- <dossier-export> <dossier-sortie> [rayon-zfe-en-mètres]
// Outil d'essai : les fichiers produits restent dans data-perso/, jamais commités (ils montrent de vrais trajets).
using System.Globalization;
using System.Text;

const double MetersPerDegree = 111_320;
const double MaxAccuracyMeters = 50;

if (args.Length is < 2 or > 3)
{
    Console.Error.WriteLine("Usage : dotnet run convertir.cs -- <dossier-export> <dossier-sortie> [rayon-zfe-en-mètres]");
    return 1;
}

var source = args[0];
var target = args[1];
var radius = 300.0;
if (args.Length == 3 && !(double.TryParse(args[2], CultureInfo.InvariantCulture, out radius) && radius > 0))
{
    Console.Error.WriteLine("Le rayon doit être un nombre positif, en mètres.");
    return 1;
}

var accelerometer = Path.Combine(source, "Accelerometer.csv");
if (!File.Exists(accelerometer))
{
    Console.Error.WriteLine($"Fichier introuvable : {accelerometer}");
    return 1;
}

Directory.CreateDirectory(target);

// 1. Accéléromètre : nanosecondes vers secondes Unix. La gravité est déjà retirée par le téléphone.
var measures = 0;
using (var writer = new StreamWriter(Path.Combine(target, "accel.csv")))
{
    writer.WriteLine("timestamp,acc_x,acc_y,acc_z");
    foreach (var row in ReadRows(accelerometer, "time", "x", "y", "z"))
    {
        writer.WriteLine($"{ToUnixSeconds(row[0])},{row[1]},{row[2]},{row[3]}");
        measures++;
    }
}

Console.WriteLine($"accel.csv : {measures} mesures");

// 2. GPS : facultatif. Les points trop imprécis sont écartés. L'heure est écrite en ISO 8601 avec le
// fuseau : le moteur la garde comme texte, l'exporteur de la visionneuse s'en sert pour placer les
// freinages (même horloge que Accelerometer.csv : colonne « time », nanosecondes Unix).
var location = Path.Combine(source, "Location.csv");
if (!File.Exists(location))
{
    Console.WriteLine("Pas de Location.csv : seul le module Safety peut être lancé.");
    return 0;
}

var points = new List<(DateTimeOffset Time, double Lat, double Lon, string Speed)>();
var rejected = 0;
foreach (var row in ReadRows(location, "time", "latitude", "longitude", "horizontalAccuracy", "speed"))
{
    if (Number(row[3]) > MaxAccuracyMeters)
    {
        rejected++;
        continue;
    }

    var time = DateTimeOffset.FromUnixTimeMilliseconds(long.Parse(row[0], CultureInfo.InvariantCulture) / 1_000_000);
    // Vitesse GPS en m/s, telle que fournie par Sensor Logger ; null si la cellule n'est pas un nombre.
    var speed = double.TryParse(row[4], CultureInfo.InvariantCulture, out var metersPerSecond) && double.IsFinite(metersPerSecond)
        ? metersPerSecond.ToString(CultureInfo.InvariantCulture)
        : "null";
    points.Add((time.ToLocalTime(), Number(row[1]), Number(row[2]), speed));
}

Console.WriteLine($"gps.json : {points.Count} points, {rejected} écartés (précision au-delà de {MaxAccuracyMeters} m)");
if (points.Count == 0)
{
    return 0;
}

WriteArray("gps.json", points.Select((p, i) =>
    string.Create(CultureInfo.InvariantCulture, $$"""{ "id": {{i + 1}}, "timestamp": "{{p.Time:yyyy-MM-dd'T'HH:mm:sszzz}}", "lat": {{p.Lat:F6}}, "lon": {{p.Lon:F6}}, "speed": {{p.Speed}} }""")));

// 3. Fausse ZFE : un octogone centré sur le point du milieu du trajet, donc traversé par le trajet.
var center = points[points.Count / 2];
var metersPerLongitudeDegree = MetersPerDegree * Math.Cos(center.Lat * Math.PI / 180);
WriteArray("zone.json", Enumerable.Range(0, 9).Select(i =>
{
    var angle = i % 8 * Math.PI / 4;
    var lat = center.Lat + radius * Math.Cos(angle) / MetersPerDegree;
    var lon = center.Lon + radius * Math.Sin(angle) / metersPerLongitudeDegree;
    return string.Create(CultureInfo.InvariantCulture, $$"""{ "lat": {{lat:F6}}, "lon": {{lon:F6}} }""");
}));
Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"zone.json : fausse ZFE de {radius:F0} m autour du milieu du trajet"));
return 0;

void WriteArray(string name, IEnumerable<string> items) =>
    File.WriteAllText(Path.Combine(target, name), "[\n  " + string.Join(",\n  ", items) + "\n]\n", new UTF8Encoding(false));

static double Number(string text) => double.Parse(text, CultureInfo.InvariantCulture);

static string ToUnixSeconds(string nanoseconds) =>
    (long.Parse(nanoseconds, CultureInfo.InvariantCulture) / 1_000_000_000m).ToString("F4", CultureInfo.InvariantCulture);

// Les colonnes sont retrouvées par leur nom : l'application les écrit dans l'ordre z, y, x.
static IEnumerable<string[]> ReadRows(string path, params string[] columns)
{
    using var reader = new StreamReader(path);
    var header = (reader.ReadLine() ?? "").Split(',');
    var indexes = columns.Select(c => Array.IndexOf(header, c)).ToArray();
    if (indexes.Contains(-1))
    {
        throw new InvalidDataException($"{path} : colonnes attendues {string.Join(", ", columns)}");
    }

    while (reader.ReadLine() is { } line)
    {
        var cells = line.Split(',');
        if (cells.Length == header.Length)
        {
            yield return indexes.Select(i => cells[i]).ToArray();
        }
    }
}
