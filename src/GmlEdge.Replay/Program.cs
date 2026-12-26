using System.Diagnostics;
using System.Globalization;
using System.Net;
using GmlEdge.Replay;

// Exporter of the replay viewer (contracts/exporter-cli.md): engine decisions → replay.json → page on localhost.
try
{
    return await RunAsync(args);
}
catch (Exception exception)
{
    // Last safety net: never a stack trace on the screen (constitution, principle V).
    Console.Error.WriteLine($"ERREUR : erreur inattendue : {exception.Message}");
    return 1;
}

static async Task<int> RunAsync(string[] args)
{
    ExporterOptions options;
    try
    {
        options = CommandLine.Parse(args);
    }
    catch (CommandLineException exception)
    {
        Console.Error.WriteLine($"ERREUR : ligne de commande : {exception.Message}");
        Console.Error.WriteLine(
            "Usage : dotnet run --project src/GmlEdge.Replay -- --zone <fichier> --gps <fichier> [--accelerometer <fichier>] [options]");
        return 2;
    }

    ReplayFile replay;
    try
    {
        replay = await ReplayBuilder.BuildAsync(options);
        ReplayWriter.Write(replay, options.Output);
    }
    catch (InputFileException exception)
    {
        Console.Error.WriteLine($"ERREUR : {exception.Path} : {exception.Problem}");
        return 1;
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
    {
        Console.Error.WriteLine($"ERREUR : {options.Output} : écriture impossible : {exception.Message}");
        return 1;
    }

    PrintSummary(replay, options.Output);
    if (options.NoOpen)
    {
        return 0;
    }

    var root = FindRepositoryRoot();
    if (root is null)
    {
        Console.Error.WriteLine("ERREUR : viewer/index.html : introuvable ; lancez la commande depuis le dossier du dépôt");
        return 1;
    }

    using var server = new LocalServer(
        Path.Combine(root, "viewer"), Path.Combine(root, "assets", "charte"), Path.GetFullPath(options.Output), options.Port);
    try
    {
        server.Start();
    }
    catch (HttpListenerException exception)
    {
        Console.Error.WriteLine($"ERREUR : port {options.Port} : serveur impossible à démarrer ({exception.Message}) ; essayez --port <n>");
        return 1;
    }

    Console.WriteLine($"Page : {server.Address}");
    Console.WriteLine("Ctrl+C pour arrêter.");
    OpenBrowser(server.Address);

    using var stop = new CancellationTokenSource();
    Console.CancelKeyPress += (_, eventArgs) =>
    {
        eventArgs.Cancel = true;
        stop.Cancel();
    };
    try
    {
        await Task.Delay(Timeout.Infinite, stop.Token);
    }
    catch (OperationCanceledException)
    {
        // Ctrl+C: normal end.
    }

    return 0;
}

static void PrintSummary(ReplayFile replay, string output)
{
    var summary = replay.Summary;
    var states = summary.PointsByState;
    Console.WriteLine($"Fichier de rejeu écrit : {output}");
    Console.WriteLine(string.Create(CultureInfo.InvariantCulture,
        $"  {summary.PointCount} points, {summary.DurationSeconds:0.#} s, OUT {states.Out} / APPROACH {states.Approach} / IN {states.In}"));
    Console.WriteLine(
        $"  {summary.HarshBrakingCount} freinage(s) violent(s), dont {summary.UnplacedBrakingCount} sans position ; accéléromètre {(summary.Accelerometer == "present" ? "présent" : "absent")}");
    Console.WriteLine(string.Create(CultureInfo.InvariantCulture,
        $"  Distances d'approche : niveau 1 {replay.Parameters.Level1WarnDistanceMeters:0} m, niveau 2 {replay.Parameters.Level2WarnDistanceMeters:0} m"));
}

// The repository folder holds viewer/index.html; looked for from the current folder, then from the program.
static string? FindRepositoryRoot()
{
    foreach (var start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
    {
        for (var folder = new DirectoryInfo(start); folder is not null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, "viewer", "index.html")))
            {
                return folder.FullName;
            }
        }
    }

    return null;
}

// VS Code sets BROWSER in a remote container: it opens the page on the local computer (principle VII).
static void OpenBrowser(string address)
{
    try
    {
        var browser = Environment.GetEnvironmentVariable("BROWSER");
        using var process = string.IsNullOrWhiteSpace(browser)
            ? Process.Start(new ProcessStartInfo(address) { UseShellExecute = true })
            : Process.Start(new ProcessStartInfo(browser, [address]) { UseShellExecute = false });
    }
    catch (Exception exception) when (exception is System.ComponentModel.Win32Exception or InvalidOperationException or PlatformNotSupportedException)
    {
        Console.WriteLine($"Navigateur introuvable : ouvrez {address}");
    }
}
