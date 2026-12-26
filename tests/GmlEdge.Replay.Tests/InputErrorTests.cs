namespace GmlEdge.Replay.Tests;

/// contracts/exporter-cli.md § Cas d'erreur : one line « ERREUR : file : problem », code 1, output unchanged,
/// no exception trace (FR-006, SC-004).
public sealed class InputErrorTests : IDisposable
{
    private const string Previous = "previous";

    private readonly string _folder = Directory.CreateTempSubdirectory("input-error-").FullName;
    private readonly string _output;

    public InputErrorTests()
    {
        _output = Path.Combine(_folder, "replay.json");
        File.WriteAllText(_output, Previous);
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static string Lyon(string name) => TestFiles.Data($"lyon/{name}");

    private static string Invalid(string name) => TestFiles.TestData($"invalid/{name}");

    private string Missing(string name) => Path.Combine(_folder, name);

    public static TheoryData<string, string, string> Cases() => new()
    {
        // case, file at fault (zone | gps | accelerometer), expected problem
        { "zone absente", "zone:missing", "fichier introuvable" },
        { "zone vide", "zone:zone-vide.json", "fichier vide" },
        { "zone JSON invalide", "zone:zone-json-invalide.json", "JSON invalide" },
        { "zone sommet invalide", "zone:zone-sommet-invalide.json", "sommet 2 invalide" },
        { "zone moins de 3 sommets distincts", "zone:zone-deux-sommets.json", "au moins 3 sommets distincts" },
        { "zone GeoJSON MultiPolygon (D5)", "zone:zone-multipolygon.geojson", "JSON invalide" },
        { "trace absente", "gps:missing", "fichier introuvable" },
        { "trace vide", "gps:trace-vide.json", "fichier vide" },
        { "trace JSON invalide", "gps:trace-json-invalide.json", "JSON invalide" },
        { "trace moins de 2 points", "gps:trace-un-point.json", "au moins 2 points" },
        { "trace coordonnées invalides", "gps:trace-coordonnees-invalides.json", "point 2 invalide" },
        { "trace heure absente", "gps:trace-heure-absente.json", "point 2" },
        { "trace heure illisible", "gps:trace-heure-illisible.json", "point 2 : heure illisible « 8h00 »" },
        { "trace heure qui recule", "gps:trace-heure-qui-recule.json", "point 2 : heure qui recule" },
        { "accéléromètre absent", "accelerometer:missing", "fichier introuvable" },
        { "accéléromètre en-tête faux", "accelerometer:accel-entete-faux.csv", "en-tête" },
        { "accéléromètre aucune ligne valide", "accelerometer:accel-aucune-ligne-valide.csv", "aucune ligne valide" },
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task Each_input_error_gives_one_message_code_1_and_keeps_the_output(string @case, string fault, string problem)
    {
        var (role, name) = (fault.Split(':')[0], fault.Split(':')[1]);
        var file = name == "missing" ? Missing($"{role}-absent") : Invalid(name);
        var zone = role == "zone" ? file : Lyon("lyon_polygon.json");
        var gps = role == "gps" ? file : Lyon("truck_gps.json");
        var accelerometer = role == "accelerometer" ? file : Lyon("accelerometer_data.csv");
        using var output = new StringWriter();
        using var error = new StringWriter();

        var code = await Exporter.RunAsync(
            ["--zone", zone, "--gps", gps, "--accelerometer", accelerometer, "--output", _output, "--no-open"], output, error);

        Assert.True(code == Exporter.InputError, @case);
        var line = Assert.Single(error.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries));
        Assert.StartsWith($"ERREUR : {file} : ", line);
        Assert.Contains(problem, line);
        Assert.DoesNotContain("   at ", error.ToString());
        Assert.DoesNotContain("Exception", error.ToString());
        Assert.Equal(Previous, File.ReadAllText(_output));
        Assert.Equal([_output], Directory.GetFiles(_folder));
    }

    [Fact]
    public async Task A_command_line_error_gives_code_2_and_the_usage()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();

        var code = await Exporter.RunAsync(["--gps", Lyon("truck_gps.json"), "--output", _output], output, error);

        Assert.Equal(Exporter.CommandLineError, code);
        Assert.StartsWith("ERREUR : ligne de commande : option --zone obligatoire", error.ToString());
        Assert.Contains("Usage :", error.ToString());
        Assert.Equal(Previous, File.ReadAllText(_output));
    }

    [Fact]
    public async Task A_valid_run_with_no_open_gives_code_0_and_the_summary()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();

        var code = await Exporter.RunAsync(
            ["--zone", Lyon("lyon_polygon.json"), "--gps", Lyon("truck_gps.json"), "--output", _output, "--no-open"], output, error);

        Assert.Equal(Exporter.Success, code);
        Assert.Empty(error.ToString());
        Assert.Contains("5 points, 40 s, OUT 2 / APPROACH 1 / IN 2", output.ToString());
        Assert.Contains("accéléromètre absent", output.ToString());
        Assert.NotEqual(Previous, File.ReadAllText(_output));
    }
}
