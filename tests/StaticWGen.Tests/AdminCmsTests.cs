using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Text.Json;
using Nuke.Common.IO;

namespace StaticWGen.Tests;

// `staticwgen serve --admin`: the Decap CMS local-backend API, driven the way the CMS calls it.
public class AdminCmsTests
{
    [Fact]
    public async Task Admin_SavesAnEntry_AndTheDevServerRebuildsIt()
    {
        var repo = (AbsolutePath)AppContext.BaseDirectory;
        while (!(repo / "StaticWGen.sln").FileExists())
            repo = repo.Parent;

        var root = (AbsolutePath)Path.Combine(Path.GetTempPath(), $"staticwgen-admin-{Guid.NewGuid():N}");
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();

        (repo / "input").Copy(root / "input");
        (repo / "themes").Copy(root / "themes");
        (root / "staticwgen.yaml").WriteAllText("site_title: Test\nsite_base_url: https://example.org\n");

        using var serve = Process.Start(new ProcessStartInfo("dotnet",
            [Path.Combine(AppContext.BaseDirectory, "StaticWGen.Cli.dll"), "serve", "--admin", "--port", $"{port}", "--root", root])
        { RedirectStandardOutput = true })!;
        serve.OutputDataReceived += (_, _) => { };
        serve.BeginOutputReadLine();
        try
        {
            var ct = TestContext.Current.CancellationToken;
            using var http = new HttpClient { BaseAddress = new Uri($"http://localhost:{port}"), Timeout = TimeSpan.FromSeconds(10) };
            string config = "";
            for (var i = 0; i < 120 && config == ""; i++)
                try { config = await http.GetStringAsync("/admin/config.yml", ct); }
                catch (Exception e) when (e is HttpRequestException or TaskCanceledException) { await Task.Delay(500, ct); }
            Assert.Contains("folder: input/posts", config);
            Assert.Contains("decap-cms@", await http.GetStringAsync("/admin/", ct));

            Task<HttpResponseMessage> Api(object body) => http.PostAsJsonAsync("/api/v1", body, ct);

            var info = await (await Api(new { action = "info" })).Content.ReadFromJsonAsync<JsonElement>(ct);
            Assert.Equal("local_fs", info.GetProperty("type").GetString());

            const string path = "input/posts/2026-01-01-from-the-cms.md";
            var raw = "---\ntitle: From the CMS\ndescription: Saved by Decap\ndate: 2026-01-01\ndraft: false\n---\nHello from the CMS.\n";
            (await Api(new { action = "persistEntry", @params = new { dataFiles = new[] { new { path, raw } }, assets = Array.Empty<object>() } })).EnsureSuccessStatusCode();
            Assert.Equal(raw, (root / path).ReadAllText());

            var listed = await (await Api(new { action = "entriesByFolder", @params = new { folder = "input/posts", extension = "md", depth = 1 } })).Content.ReadAsStringAsync(ct);
            Assert.Contains(path, listed);

            // Outside input/, and cross-site callers, are refused.
            Assert.Equal(HttpStatusCode.UnprocessableEntity, (await Api(new { action = "getEntry", @params = new { path = "staticwgen.yaml" } })).StatusCode);
            using var crossSite = new HttpRequestMessage(HttpMethod.Post, "/api/v1") { Content = JsonContent.Create(new { action = "info" }) };
            crossSite.Headers.Add("Origin", "https://evil.example");
            Assert.Equal(HttpStatusCode.Forbidden, (await http.SendAsync(crossSite, ct)).StatusCode);

            var page = root / "output" / "posts" / "2026-01-01-from-the-cms.html";
            for (var i = 0; i < 60 && !page.FileExists(); i++)
                await Task.Delay(500, ct);
            Assert.Contains("Hello from the CMS.", page.ReadAllText());
        }
        finally
        {
            serve.Kill(entireProcessTree: true);
            await serve.WaitForExitAsync(TestContext.Current.CancellationToken);
            root.DeleteDirectory();
        }
    }
}
