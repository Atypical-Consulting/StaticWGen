using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Nuke.Common.IO;
using Scriban;
using Scriban.Parsing;
using Scriban.Runtime;
using YamlDotNet.Serialization;

namespace StaticWGen.Core;

/// <summary>
/// The one way a page is rendered: a theme layout, its partials, the site's data/ files and the menu.
/// </summary>
public partial class Site
{
    public AbsolutePath DataDirectory => RootDirectory / "data";

    /// <summary>The theme's main template, used by list pages and by any page without a layout.</summary>
    AbsolutePath DefaultLayout => TemplateDirectory / "template.html";

    static readonly Regex PostPattern = new(@"^\d{4}-\d{2}-\d{2}");

    /// <summary>Where a page lands, mirroring input/ like Hugo sections: input/docs/setup.md → docs/setup.html.</summary>
    string PagePath(AbsolutePath file) =>
        Path.ChangeExtension(InputDirectory.GetRelativePathTo(file).ToString(), ".html").Replace('\\', '/');

    /// <summary>
    /// The output file a link or image of <paramref name="page"/> points to: "/x" (or "{base_path}/x") from the
    /// site root, "x" from the page's own folder. Null for external URLs (http:, mailto:, data:, //cdn).
    /// </summary>
    AbsolutePath? OutputFileFor(AbsolutePath page, string url)
    {
        var path = Uri.UnescapeDataString(url.Split('#')[0].Split('?')[0]);
        if (path.Length == 0 || path.Contains(':') || path.StartsWith("//"))
            return null;
        if (!path.StartsWith('/'))
            return (AbsolutePath)Path.GetFullPath(Path.Combine(page.Parent, path));
        if (BasePath.Length > 0 && (path == BasePath || path.StartsWith(BasePath + "/")))
            path = path[BasePath.Length..];
        return OutputDirectory / path.TrimStart('/');
    }

    /// <summary>Root-relative URLs in content ("/assets/x.png") follow the site's sub-path, e.g. on GitHub Pages.</summary>
    string WithBasePath(string html) => BasePath.Length == 0
        ? html
        : Regex.Replace(html, "(src|href|srcset)=\"/(?!/)", $"$1=\"{BasePath}/");

    /// <summary>
    /// Front-matter <c>layout: x</c> picks <c>layouts/x.html</c> of the theme; posts use
    /// <c>layouts/post.html</c> when the theme has one; everything else <c>template.html</c>.
    /// </summary>
    AbsolutePath LayoutFor(AbsolutePath file, Dictionary<string, string> metadata)
    {
        if (metadata.TryGetValue("layout", out var layout) && !string.IsNullOrWhiteSpace(layout))
        {
            var path = ThemePath($"layouts/{layout}.html");
            return path.FileExists()
                ? path
                : throw new FileNotFoundException($"{file.Name}: layout '{layout}' not found, expected themes/{Theme}/layouts/{layout}.html");
        }

        var post = ThemePath("layouts/post.html");
        return PostPattern.IsMatch(file.NameWithoutExtension) && post.FileExists() ? post : DefaultLayout;
    }

    /// <summary>data/menu.yaml when the site has one (a list of title/url), else every visible page.</summary>
    object Menu()
    {
        if (LoadData().TryGetValue("menu", out var menu))
            return menu!;

        return InputDirectory.GlobFiles("**/*.md")
            .Select(file => (Slug: file.NameWithoutExtension, Path: PagePath(file), MarkdownService.ParseMarkdownFile(file).Metadata))
            .Where(page => StatusOf(page.Metadata) is not (ContentStatus.Excluded or ContentStatus.Archived))
            .Where(page => page.Path is not ("index.html" or "404.html"))
            .Where(page => !page.Slug.Contains('.')) // translations (about.fr)
            .Where(page => !PostPattern.IsMatch(page.Slug))
            .Where(page => !(page.Metadata.TryGetValue("menu", out var m) && m.Equals("false", StringComparison.OrdinalIgnoreCase)))
            .Select(page => new MenuItem
            {
                Title = page.Metadata.TryGetValue("title", out var t) && !string.IsNullOrWhiteSpace(t) ? t : page.Slug,
                Url = page.Path,
            })
            .ToList();
    }

    string Render(AbsolutePath layout, object model)
    {
        var template = Template.Parse(layout.ReadAllText(), layout);
        if (template.HasErrors)
            throw new InvalidOperationException($"{layout}: {string.Join("; ", template.Messages)}");

        var globals = new ScriptObject();
        globals.Import(model);
        globals["data"] = LoadData();
        var context = new TemplateContext { TemplateLoader = new ThemePartials(this), EnableRelaxedMemberAccess = true };
        context.PushGlobal(globals);
        return template.Render(context);
    }

    // data/*.yaml|yml|json, each as data.<file name> in templates.
    // ponytail: re-read for every page; cache per build if a big data/ folder ever shows in a profile.
    ScriptObject LoadData()
    {
        var data = new ScriptObject();
        if (!DataDirectory.DirectoryExists())
            return data;

        var yaml = new DeserializerBuilder().Build();
        foreach (var file in DataDirectory.GlobFiles("*.yaml", "*.yml", "*.json"))
            data[file.NameWithoutExtension] = ToScript(yaml.Deserialize<object>(file.ReadAllText()));
        return data;
    }

    static object? ToScript(object? value) => value switch
    {
        IDictionary<object, object> map => map.Aggregate(new ScriptObject(), (obj, entry) =>
        {
            obj[entry.Key.ToString()!] = ToScript(entry.Value);
            return obj;
        }),
        IList<object> list => new ScriptArray(list.Select(ToScript)),
        _ => value,
    };

    /// <summary><c>{{ include 'footer' }}</c> loads <c>partials/footer.html</c> of the theme (or of themes/default).</summary>
    sealed class ThemePartials(Site site) : ITemplateLoader
    {
        public string GetPath(TemplateContext context, SourceSpan callerSpan, string templateName) =>
            site.ThemePath($"partials/{(Path.HasExtension(templateName) ? templateName : templateName + ".html")}");

        public string Load(TemplateContext context, SourceSpan callerSpan, string templatePath) =>
            File.Exists(templatePath) ? File.ReadAllText(templatePath) : throw new FileNotFoundException($"Partial not found: {templatePath}");

        public ValueTask<string?> LoadAsync(TemplateContext context, SourceSpan callerSpan, string templatePath) =>
            new(Load(context, callerSpan, templatePath));
    }

    record MenuItem
    {
        public required string Title { get; init; }
        public required string Url { get; init; }
    }
}
