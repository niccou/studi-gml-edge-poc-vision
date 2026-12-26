using System.Diagnostics;
using System.Globalization;
using System.Net;

namespace GmlEdge.Replay;

/// <summary>
/// The exporter command (contracts/exporter-cli.md): engine decisions → replay.json → page on localhost.
/// Every error becomes one « ERREUR : file : problem » line and an exit code; nothing else escapes.
/// </summary>
internal static class Exporter
{
    /// <summary>Exit code when everything went well.</summary>
    public const int Success = 0;

    /// <summary>Exit code for an input file that is missing or unusable, or an output that cannot be written.</summary>
    public const int InputError = 1;

    /// <summary>Exit code for an invalid command line.</summary>
    public const int CommandLineError = 2;

    /// <summary>Runs the command; with --no-open it returns as soon as the file is written.</summary>
    public static async Task<int> RunAsync(string[] args, TextWriter output, TextWriter error)
    {
        try
        {
            return await RunCheckedAsync(args, output, error);
        }
        catch (Exception exception)
        {
            // Last safety net: never a stack trace on the screen (constitution, principle V).
            error.WriteLine($"ERREUR : erreur inattendue : {exception.Message}");
            return InputError;
        }
    }

    private static async Task<int> RunCheckedAsync(string[] args, TextWriter output, TextWriter error)
    {
        ExporterOptions options;
        try
        {
            options = CommandLine.Parse(args);
        }
        catch (CommandLineException exception)
        {
            error.WriteLine($"ERREUR : ligne de commande : {exception.Message}");
            error.WriteLine(
                "Usage : dotnet run --project src/GmlEdge.Replay -- --zone <fichier> --gps <fichier> [--accelerometer <fichier>] [options]");
            return CommandLineError;
        }

        ReplayFile replay;
        try
        {
            replay = await ReplayBuilder.BuildAsync(options);
            ReplayWriter.Write(replay, options.Output);
        }
        catch (InputFileException exception)
        {
            error.WriteLine($"ERREUR : {exception.Path} : {exception.Problem}");
            return InputError;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            error.WriteLine($"ERREUR : {options.Output} : écriture impossible : {exception.Message}");
            return InputError;
        }

        PrintSummary(replay, options.Output, output);
        return options.NoOpen ? Success : await ServeAsync(options, output, error);
    }

    private static async Task<int> ServeAsync(ExporterOptions options, TextWriter output, TextWriter error)
    {
        var root = FindRepositoryRoot();
        if (root is null)
        {
            error.WriteLine("ERREUR : viewer/index.html : introuvable ; lancez la commande depuis le dossier du dépôt");
            return InputError;
        }

        using var server = new LocalServer(
            Path.Combine(root, "viewer"), Path.Combine(root, "assets", "charte"), Path.GetFullPath(options.Output), options.Port);
        try
        {
            server.Start();
        }
        catch (HttpListenerException exception)
        {
            error.WriteLine($"ERREUR : port {options.Port} : serveur impossible à démarrer ({exception.Message}) ; essayez --port <n>");
            return InputError;
        }

        output.WriteLine($"Page : {server.Address}");
        output.WriteLine("Ctrl+C pour arrêter.");
        OpenBrowser(server.Address, output);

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

        return Success;
    }

    private static void PrintSummary(ReplayFile replay, string path, TextWriter output)
    {
        var summary = replay.Summary;
        var states = summary.PointsByState;
        output.WriteLine($"Fichier de rejeu écrit : {path}");
        output.WriteLine(string.Create(CultureInfo.InvariantCulture,
            $"  {summary.PointCount} points, {summary.DurationSeconds:0.#} s, OUT {states.Out} / APPROACH {states.Approach} / IN {states.In}"));
        output.WriteLine(
            $"  {summary.HarshBrakingCount} freinage(s) violent(s), dont {summary.UnplacedBrakingCount} sans position ; accéléromètre {(summary.Accelerometer == "present" ? "présent" : "absent")}");
        output.WriteLine(string.Create(CultureInfo.InvariantCulture,
            $"  Distances d'approche : niveau 1 {replay.Parameters.Level1WarnDistanceMeters:0} m, niveau 2 {replay.Parameters.Level2WarnDistanceMeters:0} m"));
    }

    // The repository folder holds viewer/index.html; looked for from the current folder, then from the program.
    private static string? FindRepositoryRoot()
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
    private static void OpenBrowser(string address, TextWriter output)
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
            output.WriteLine($"Navigateur introuvable : ouvrez {address}");
        }
    }
}
