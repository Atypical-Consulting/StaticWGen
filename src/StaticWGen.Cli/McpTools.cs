using System.ComponentModel;
using System.Reflection;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using Nuke.Common.IO;
using Serilog;
using Serilog.Core;
using Serilog.Events;
using Serilog.Formatting.Display;
using StaticWGen.Core;
using StaticWGen.Core.Services;

/// <summary>`staticwgen mcp`: the site in the current folder, as MCP tools over stdio.</summary>
static class McpTools
{
    static readonly Lock Gate = new();

    public static async Task Serve()
    {
        var options = new McpServerOptions
        {
            ServerInfo = new() { Name = "staticwgen", Version = typeof(McpTools).Assembly.GetName().Version!.ToString(3) },
            ToolCollection = [.. typeof(McpTools).GetMethods()
                .Where(m => m.GetCustomAttribute<McpServerToolAttribute>() is not null)
                .Select(m => McpServerTool.Create(m))],
        };
        await using var server = McpServer.Create(new StdioServerTransport("staticwgen"), options);
        await server.RunAsync();
    }

    [McpServerTool(Name = "list_content", ReadOnly = true)]
    [Description("List the site's Markdown files (paths relative to input/) with title, date and status: Published, Draft, Scheduled or Archived.")]
    public static string ListContent() => Run(site => string.Join('\n', site.InputDirectory.GlobFiles("**/*.md").Select(file =>
    {
        var meta = MarkdownService.ExtractMetadata(file.ReadAllText(), file.Name);
        return $"{site.InputDirectory.GetRelativePathTo(file)} | {meta.GetValueOrDefault("title")} | {meta.GetValueOrDefault("date")} | {MarkdownService.GetContentStatus(meta)}";
    })));

    [McpServerTool(Name = "read_page", ReadOnly = true)]
    [Description("Read a Markdown file of the site: YAML front-matter, then the body.")]
    public static string ReadPage([Description("Path relative to input/, e.g. about.md")] string path) =>
        Run(site => MarkdownFile(site, path).ReadAllText());

    [McpServerTool(Name = "write_page", Destructive = true)]
    [Description("Create or replace a Markdown file of the site. Start it with YAML front-matter (title, description, date, keywords, draft).")]
    public static string WritePage(
        [Description("Path relative to input/, e.g. about.md")] string path,
        [Description("The whole file: front-matter and Markdown body")] string content) => Run(site =>
    {
        var file = MarkdownFile(site, path);
        file.WriteAllText(content); // creates missing folders
        return $"Wrote input/{site.InputDirectory.GetRelativePathTo(file)}";
    });

    [McpServerTool(Name = "new_post")]
    [Description("Add a dated blog post to input/ as a draft (draft: true), ready to fill with write_page.")]
    public static string NewPost(
        string title,
        [Description("Comma-separated tags")] string tags = "",
        string author = "") => Run(site =>
    {
        site.NewPost(title, tags, author);
        return "";
    });

    [McpServerTool(Name = "build")]
    [Description("Build the site into output/: HTML, blog, tags, feed, sitemap, search index, then validation (links, accessibility, SEO). Returns the build log; fails with the validation errors.")]
    public static string Build([Description("Also publish draft posts")] bool includeDrafts = false) => Run(site =>
    {
        site.IncludeDrafts = includeDrafts;
        site.Build();
        return "";
    });

    [McpServerTool(Name = "list_themes", ReadOnly = true)]
    [Description("List the themes under themes/; the current one (staticwgen.yaml 'theme') is marked.")]
    public static string ListThemes() => Run(site => string.Join('\n', (site.RootDirectory / "themes").GetDirectories()
        .Select(dir => dir.Name == site.Theme ? $"{dir.Name} (current)" : dir.Name)));

    // One site operation, its log captured: the log comes back with the result, or as the error.
    static string Run(Func<Site, string> operation)
    {
        lock (Gate) // ponytail: one operation at a time, as builds share output/
        {
            var log = new StringWriter();
            Log.Logger = new LoggerConfiguration().WriteTo.Sink(new TextSink(log)).CreateLogger();
            try
            {
                return $"{operation(Program.LoadSite(new()))}\n{log}".Trim();
            }
            catch (Exception ex)
            {
                throw new McpException($"{log}{ex.Message}".Trim());
            }
        }
    }

    // Trust boundary: tools only touch Markdown files inside input/.
    static AbsolutePath MarkdownFile(Site site, string path)
    {
        var file = (AbsolutePath)Path.GetFullPath(path, site.InputDirectory);
        var relative = Path.GetRelativePath(site.InputDirectory, file);
        if (relative == ".." || relative.StartsWith($"..{Path.DirectorySeparatorChar}") || Path.IsPathRooted(relative) || file.Extension != ".md")
            throw new ArgumentException($"'{path}' is not a Markdown file under input/.");
        return file;
    }

    sealed class TextSink(TextWriter writer) : ILogEventSink
    {
        readonly MessageTemplateTextFormatter format = new("{Message:lj}{NewLine}");
        public void Emit(LogEvent logEvent) => format.Format(logEvent, writer);
    }
}
