using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Nuke.Common.IO;

namespace StaticWGen.Tests;

// `staticwgen mcp` driven over stdio by a real MCP client, the way an agent uses it.
public class McpServerTests
{
    [Fact]
    public async Task Mcp_WritesContentAndBuildsTheSite()
    {
        var repo = (AbsolutePath)AppContext.BaseDirectory;
        while (!(repo / "StaticWGen.sln").FileExists())
            repo = repo.Parent;

        var root = (AbsolutePath)Path.Combine(Path.GetTempPath(), $"staticwgen-mcp-{Guid.NewGuid():N}");
        try
        {
            (repo / "input").Copy(root / "input");
            (repo / "themes").Copy(root / "themes");
            (root / "staticwgen.yaml").WriteAllText("site_title: Test\nsite_base_url: https://example.org\n");

            var cli = Path.Combine(AppContext.BaseDirectory, "StaticWGen.Cli.dll");
            await using var client = await McpClient.CreateAsync(new StdioClientTransport(new()
            {
                Command = "dotnet",
                Arguments = [cli, "mcp", "--root", root],
            }), cancellationToken: TestContext.Current.CancellationToken);

            async Task<CallToolResult> Call(string tool, Dictionary<string, object?>? args = null) =>
                await client.CallToolAsync(tool, args, cancellationToken: TestContext.Current.CancellationToken);
            static string Text(CallToolResult result) => string.Join("\n", result.Content.OfType<TextContentBlock>().Select(c => c.Text));

            Assert.Contains("default (current)", Text(await Call("list_themes")));

            Assert.NotEqual(true, (await Call("new_post", new() { ["title"] = "Hello MCP" })).IsError);
            Assert.Contains("hello-mcp.md | Hello MCP |", Text(await Call("list_content")));

            var escape = await Call("write_page", new() { ["path"] = "../staticwgen.yaml", ["content"] = "x" });
            Assert.True(escape.IsError);
            Assert.Contains("site_title", (root / "staticwgen.yaml").ReadAllText());

            Assert.NotEqual(true, (await Call("write_page", new() { ["path"] = "notes/mcp.md", ["content"] = "---\ntitle: \"From MCP\"\ndescription: \"Written by an agent\"\n---\n# From MCP\n" })).IsError);
            Assert.Contains("From MCP", Text(await Call("read_page", new() { ["path"] = "notes/mcp.md" })));

            var build = await Call("build", new() { ["includeDrafts"] = true });
            Assert.True(build.IsError is not true, Text(build));
            Assert.Single((root / "output" / "posts").GlobFiles("*-hello-mcp.html"));
            Assert.True((root / "output" / "notes" / "mcp.html").FileExists());
        }
        finally
        {
            root.DeleteDirectory();
        }
    }
}
