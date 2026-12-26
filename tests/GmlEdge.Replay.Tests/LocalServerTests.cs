using System.Net;
using System.Net.Sockets;

namespace GmlEdge.Replay.Tests;

/// D4: the exporter serves the page, the replay file and the charter, nothing else.
public sealed class LocalServerTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("local-server-").FullName;
    private readonly LocalServer _server;
    private readonly HttpClient _client;

    public LocalServerTests()
    {
        Directory.CreateDirectory(Path.Combine(_root, "viewer", "js"));
        Directory.CreateDirectory(Path.Combine(_root, "assets", "charte"));
        Directory.CreateDirectory(Path.Combine(_root, "engine"));
        File.WriteAllText(Path.Combine(_root, "viewer", "index.html"), "<html>page</html>");
        File.WriteAllText(Path.Combine(_root, "viewer", "js", "app.js"), "// app");
        File.WriteAllText(Path.Combine(_root, "assets", "charte", "logo-gml.svg"), "<svg/>");
        File.WriteAllText(Path.Combine(_root, "engine", "secret.txt"), "engine");
        File.WriteAllText(Path.Combine(_root, "out.json"), "{\"formatVersion\":1}");
        var port = FreePort();
        _server = new LocalServer(Path.Combine(_root, "viewer"), Path.Combine(_root, "assets", "charte"), Path.Combine(_root, "out.json"), port);
        _server.Start();
        _client = new HttpClient { BaseAddress = new Uri($"http://localhost:{port}/") };
    }

    public void Dispose()
    {
        _client.Dispose();
        _server.Dispose();
        Directory.Delete(_root, recursive: true);
    }

    [Theory]
    [InlineData("", "<html>page</html>", "text/html")]
    [InlineData("js/app.js", "// app", "text/javascript")]
    [InlineData("replay.json", "{\"formatVersion\":1}", "application/json")]
    [InlineData("assets/charte/logo-gml.svg", "<svg/>", "image/svg+xml")]
    public async Task Serves_the_page_files(string path, string content, string mediaType)
    {
        using var response = await _client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(mediaType, response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(content, await response.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("missing.js")]
    [InlineData("../engine/secret.txt")]
    [InlineData("%2e%2e/engine/secret.txt")]
    [InlineData("assets/charte/%2e%2e/%2e%2e/engine/secret.txt")]
    [InlineData("js/%2e%2e%2f%2e%2e%2fengine/secret.txt")]
    public async Task Refuses_anything_outside_the_served_folders(string path)
    {
        using var response = await _client.GetAsync(path);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
