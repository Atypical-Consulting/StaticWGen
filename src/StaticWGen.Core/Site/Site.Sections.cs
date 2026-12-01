using System.Globalization;
using System.Linq;
using System.Net;
using Nuke.Common.IO;
using static Serilog.Log;

namespace StaticWGen.Core;

public partial class Site
{
    /// <summary>
    /// Hugo-style sections: a folder of input/ with pages but no index.md gets &lt;folder&gt;/index.html
    /// listing them, newest first. Write the folder's index.md to take the page over.
    /// </summary>
    public void GenerateSectionIndexes()
    {
        var sections = InputDirectory.GlobFiles("**/*.md")
            .Where(file => file.Parent != InputDirectory && !file.NameWithoutExtension.Contains('.')) // not translations
            .Select(file => (File: file, MarkdownService.ParseMarkdownFile(file).Metadata))
            .Where(page => StatusOf(page.Metadata) != ContentStatus.Excluded)
            .GroupBy(page => page.File.Parent)
            .Where(section => !(section.Key / "index.md").FileExists())
            .ToList();
        if (sections.Count == 0)
            return;

        var menu = Menu();
        foreach (var section in sections)
        {
            var path = InputDirectory.GetRelativePathTo(section.Key).ToString().Replace('\\', '/');
            var title = CultureInfo.InvariantCulture.TextInfo.ToTitleCase(section.Key.Name.Replace('-', ' '));
            string Field(System.Collections.Generic.Dictionary<string, string> m, string key) =>
                WebUtility.HtmlEncode(m.TryGetValue(key, out var value) ? value : "");

            var content = $"<h1>{WebUtility.HtmlEncode(title)}</h1>\n";
            foreach (var page in section.OrderByDescending(p => p.Metadata.GetValueOrDefault("date", "")).ThenBy(p => p.File.Name))
            {
                var pageTitle = Field(page.Metadata, "title") is { Length: > 0 } t ? t : page.File.NameWithoutExtension;
                content += "<article style=\"margin-bottom: 1.5rem;\">\n";
                content += $"  <h2><a href=\"{BasePath}/{PagePath(page.File)}\">{pageTitle}</a></h2>\n";
                if (Field(page.Metadata, "date") is { Length: > 0 } date)
                    content += $"  <small><time datetime=\"{date}\">{date}</time></small>\n";
                if (Field(page.Metadata, "description") is { Length: > 0 } description)
                    content += $"  <p>{description}</p>\n";
                content += "</article>\n";
            }

            var pageUrl = $"{SiteBaseUrl.TrimEnd('/')}/{path}/index.html";
            (OutputDirectory / path / "index.html").WriteAllText(Render(DefaultLayout, new
            {
                site_title = SiteTitle,
                page_title = title,
                description = $"{title}: {section.Count()} pages",
                keywords = "",
                author = "",
                date = "",
                iso_date = "",
                og_type = "website",
                schema_type = "CollectionPage",
                content,
                toc = "",
                page_url = pageUrl,
                canonical_url = pageUrl,
                image_url = "",
                base_path = BasePath,
                menu,
                tags = System.Array.Empty<object>(),
            }));
            Information("Generated section index: {Path}/index.html ({Count} pages)", path, section.Count());
        }
    }
}
