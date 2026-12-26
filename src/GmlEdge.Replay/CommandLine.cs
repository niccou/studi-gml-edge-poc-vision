using System.Globalization;

namespace GmlEdge.Replay;

/// <summary>Options of the exporter (contracts/exporter-cli.md).</summary>
internal sealed record ExporterOptions(
    string Zone,
    string Gps,
    string? Accelerometer,
    string Output,
    double Level1DistanceMeters,
    double Level2DistanceMeters,
    decimal ThresholdMps2,
    int WindowMs,
    int RefractoryMs,
    bool NoOpen,
    int Port);

/// <summary>The command line is invalid; exit code 2 (contracts/exporter-cli.md).</summary>
internal sealed class CommandLineException(string message) : Exception(message);

/// <summary>Reads the options; defaults are those of the POC command line (research.md R1).</summary>
internal static class CommandLine
{
    private static readonly HashSet<string> ValueOptions =
    [
        "--zone", "--gps", "--accelerometer", "--output", "--level1-distance-m", "--level2-distance-m",
        "--threshold", "--window-ms", "--refractory-ms", "--port",
    ];

    /// <summary>Parses the arguments. O(number of arguments).</summary>
    /// <exception cref="CommandLineException">Unknown or missing option, or value out of range.</exception>
    public static ExporterOptions Parse(IReadOnlyList<string> arguments)
    {
        var values = new Dictionary<string, string>();
        var noOpen = false;
        for (var index = 0; index < arguments.Count; index++)
        {
            var name = arguments[index];
            if (name == "--no-open")
            {
                noOpen = true;
            }
            else if (ValueOptions.Contains(name))
            {
                if (index + 1 >= arguments.Count)
                {
                    throw new CommandLineException($"valeur attendue après {name}");
                }

                values[name] = arguments[++index];
            }
            else
            {
                throw new CommandLineException($"option inconnue : {name}");
            }
        }

        var level1 = ReadNumber(values, "--level1-distance-m", 2000, value => value > 0, "un nombre strictement positif");
        var level2 = ReadNumber(values, "--level2-distance-m", 500, value => value > 0, "un nombre strictement positif");
        if (level2 >= level1)
        {
            throw new CommandLineException(
                string.Create(CultureInfo.InvariantCulture, $"--level2-distance-m doit être inférieure à --level1-distance-m ({level1})"));
        }

        return new ExporterOptions(
            Zone: Required(values, "--zone"),
            Gps: Required(values, "--gps"),
            Accelerometer: values.GetValueOrDefault("--accelerometer"),
            Output: values.GetValueOrDefault("--output") ?? Path.Combine("viewer", "replay.json"),
            Level1DistanceMeters: level1,
            Level2DistanceMeters: level2,
            ThresholdMps2: (decimal)ReadNumber(values, "--threshold", -2.5, value => value < 0, "un nombre strictement négatif"),
            WindowMs: ReadInteger(values, "--window-ms", 300, value => value >= 0, "un entier positif ou nul"),
            RefractoryMs: ReadInteger(values, "--refractory-ms", 2000, value => value >= 0, "un entier positif ou nul"),
            NoOpen: noOpen,
            Port: ReadInteger(values, "--port", 8080, value => value is >= 1 and <= 65535, "un entier entre 1 et 65535"));
    }

    private static string Required(Dictionary<string, string> values, string name) =>
        values.GetValueOrDefault(name) ?? throw new CommandLineException($"option {name} obligatoire");

    private static double ReadNumber(
        Dictionary<string, string> values, string name, double fallback, Func<double, bool> isValid, string expected)
    {
        if (!values.TryGetValue(name, out var text))
        {
            return fallback;
        }

        return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
            && double.IsFinite(value) && isValid(value)
            ? value
            : throw new CommandLineException($"{name} : {expected} est attendu");
    }

    private static int ReadInteger(
        Dictionary<string, string> values, string name, int fallback, Func<int, bool> isValid, string expected)
    {
        if (!values.TryGetValue(name, out var text))
        {
            return fallback;
        }

        return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) && isValid(value)
            ? value
            : throw new CommandLineException($"{name} : {expected} est attendu");
    }
}
