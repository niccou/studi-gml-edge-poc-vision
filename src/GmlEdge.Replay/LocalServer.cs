using System.Net;

namespace GmlEdge.Replay;

/// <summary>
/// Serves the page on http://localhost:port (D4): viewer/ under /, assets/charte/ under /assets/charte/ and the
/// replay file under /replay.json. Nothing outside these folders is ever served.
/// </summary>
internal sealed class LocalServer(string viewerFolder, string charterFolder, string replayPath, int port) : IDisposable
{
    private const string CharterPrefix = "assets/charte/";

    private static readonly Dictionary<string, string> MediaTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".html"] = "text/html; charset=utf-8",
        [".js"] = "text/javascript; charset=utf-8",
        [".mjs"] = "text/javascript; charset=utf-8",
        [".css"] = "text/css; charset=utf-8",
        [".json"] = "application/json; charset=utf-8",
        [".svg"] = "image/svg+xml",
        [".png"] = "image/png",
    };

    private readonly HttpListener _listener = new() { Prefixes = { $"http://localhost:{port}/" } };
    private readonly CancellationTokenSource _stop = new();

    /// <summary>Address of the page.</summary>
    public string Address => $"http://localhost:{port}/";

    /// <summary>Starts listening and answering in the background. O(1).</summary>
    /// <exception cref="HttpListenerException">The port is already used.</exception>
    public void Start()
    {
        _listener.Start();
        _ = Task.Run(ServeAsync);
    }

    /// <summary>Stops the server.</summary>
    public void Dispose()
    {
        _stop.Cancel();
        _listener.Close();
        _stop.Dispose();
    }

    private async Task ServeAsync()
    {
        while (!_stop.IsCancellationRequested)
        {
            HttpListenerContext context;
            try
            {
                context = await _listener.GetContextAsync();
            }
            catch (Exception exception) when (exception is HttpListenerException or ObjectDisposedException or InvalidOperationException)
            {
                return;
            }

            _ = Task.Run(() => Answer(context));
        }
    }

    private void Answer(HttpListenerContext context)
    {
        using var response = context.Response;
        try
        {
            var file = Resolve(context.Request.Url?.AbsolutePath ?? "/");
            if (file is null || !File.Exists(file))
            {
                response.StatusCode = (int)HttpStatusCode.NotFound;
                return;
            }

            response.ContentType = MediaTypes.GetValueOrDefault(Path.GetExtension(file), "application/octet-stream");
            response.Headers["Cache-Control"] = "no-store";
            var bytes = File.ReadAllBytes(file);
            response.ContentLength64 = bytes.Length;
            response.OutputStream.Write(bytes);
        }
        catch (Exception exception) when (exception is IOException or HttpListenerException or UnauthorizedAccessException)
        {
            // The browser gave up or the file is being rewritten; the next request will try again.
        }
    }

    // Maps a URL path to a file, or null when it would leave the served folders.
    private string? Resolve(string urlPath)
    {
        var relative = Uri.UnescapeDataString(urlPath).TrimStart('/');
        if (relative.Length == 0)
        {
            relative = "index.html";
        }

        if (relative == "replay.json")
        {
            return replayPath;
        }

        return relative.StartsWith(CharterPrefix, StringComparison.Ordinal)
            ? Inside(charterFolder, relative[CharterPrefix.Length..])
            : Inside(viewerFolder, relative);
    }

    private static string? Inside(string folder, string relative)
    {
        var root = Path.GetFullPath(folder) + Path.DirectorySeparatorChar;
        var full = Path.GetFullPath(Path.Combine(root, relative));
        return full.StartsWith(root, StringComparison.Ordinal) ? full : null;
    }
}
