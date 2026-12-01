using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Nuke.Common;
using Nuke.Common.IO;
using Scriban;
using static Serilog.Log;

namespace StaticWGen.Core;

public partial class Site
{
    /// <summary>
    /// Taxonomy pages: tags (from <c>keywords</c>), plus one per field listed in <see cref="Taxonomies"/>,
    /// e.g. <c>categories: a, b</c> in front-matter gives categories.html and categories/a.html.
    /// </summary>
    public void GenerateTagPages()
    {
        foreach (var taxonomy in AllTaxonomies())
            GenerateTaxonomy(taxonomy);
    }

    record Taxonomy(string Name, string Field, string Label);

    IEnumerable<Taxonomy> AllTaxonomies() => Taxonomies
        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Select(field => new Taxonomy(field.ToLowerInvariant(), field, CultureInfo.InvariantCulture.TextInfo.ToTitleCase(field)))
        .Prepend(new Taxonomy("tags", "keywords", "Tag"));

    void GenerateTaxonomy(Taxonomy taxonomy)
    {
        Information("Generating {Taxonomy} pages...", taxonomy.Name);

        var tagMap = CollectTags(taxonomy);

        if (tagMap.Count == 0)
        {
            Warning("No {Taxonomy} found. Skipping {Taxonomy} page generation.", taxonomy.Name, taxonomy.Name);
            return;
        }

        var menu = Menu();

        var tagsDir = OutputDirectory / taxonomy.Name;
        tagsDir.CreateDirectory();

        GenerateTagIndex(taxonomy, tagMap, menu);
        GenerateIndividualTagPages(taxonomy, tagMap, menu);

        Information("{Taxonomy} pages generated: {Count} terms", taxonomy.Name, tagMap.Count);
    }

    private Dictionary<string, List<TaggedPage>> CollectTags(Taxonomy taxonomy)
    {
        var tagMap = new Dictionary<string, List<TaggedPage>>(StringComparer.OrdinalIgnoreCase);
        var markdownFiles = InputDirectory.GlobFiles("**/*.md");

        foreach (var file in markdownFiles)
        {
            var (metadata, _) = MarkdownService.ParseMarkdownFile(file);

            // Skip drafts, scheduled, excluded, and translation files
            var status = StatusOf(metadata);
            if (status == ContentStatus.Excluded)
                continue;
            if (metadata.ContainsKey("translationOf") && file.NameWithoutExtension.Contains('.'))
                continue;

            if (!metadata.TryGetValue(taxonomy.Field, out var keywordsStr) || string.IsNullOrWhiteSpace(keywordsStr))
                continue;

            var tags = keywordsStr.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var pageTitle = metadata.TryGetValue("title", out var title) ? title : file.NameWithoutExtension;
            var pageDate = metadata.TryGetValue("date", out var date) ? date : "";

            foreach (var tag in tags)
            {
                var normalizedTag = tag.ToLowerInvariant();
                if (!tagMap.ContainsKey(normalizedTag))
                    tagMap[normalizedTag] = new List<TaggedPage>();

                tagMap[normalizedTag].Add(new TaggedPage
                {
                    Title = pageTitle,
                    Url = $"{BasePath}/{PagePath(file)}",
                    Date = pageDate
                });
            }
        }

        return tagMap;
    }

    private void GenerateTagIndex(Taxonomy taxonomy, Dictionary<string, List<TaggedPage>> tagMap, object menu)
    {
        var sortedTags = tagMap.OrderBy(t => t.Key).ToList();

        var tagListHtml = $"<h1>{IndexTitle(taxonomy)}</h1>\n<div style=\"display: flex; flex-wrap: wrap; gap: 0.5rem;\">\n";
        foreach (var tag in sortedTags)
        {
            tagListHtml += $"  <a href=\"{BasePath}/{taxonomy.Name}/{Uri.EscapeDataString(tag.Key)}.html\" " +
                           $"style=\"display: inline-block; padding: 0.25rem 0.75rem; " +
                           $"border-radius: 1rem; text-decoration: none;\">" +
                           $"{tag.Key} ({tag.Value.Count})</a>\n";
        }
        tagListHtml += "</div>";

        var templateData = new
        {
            site_title = SiteTitle,
            page_title = IndexTitle(taxonomy),
            description = $"Browse all {taxonomy.Name}",
            keywords = "",
            author = "",
            date = "",
            content = tagListHtml,
            page_url = $"{SiteBaseUrl.TrimEnd('/')}/{taxonomy.Name}.html",
            image_url = "",
            base_path = BasePath,
            menu,
            tags = Array.Empty<object>()
        };

        var finalHtml = Render(DefaultLayout, templateData);
        var outputFile = OutputDirectory / $"{taxonomy.Name}.html";
        outputFile.WriteAllText(finalHtml);

        Information("Generated tag index: {File}", outputFile);
    }

    private void GenerateIndividualTagPages(Taxonomy taxonomy, Dictionary<string, List<TaggedPage>> tagMap, object menu)
    {
        var postsPerPage = 10;

        foreach (var (tag, pages) in tagMap)
        {
            var sortedPages = pages.OrderByDescending(p => p.Date).ToList();
            var totalPages = (int)Math.Ceiling((double)sortedPages.Count / postsPerPage);

            for (var page = 1; page <= totalPages; page++)
            {
                var pagePosts = sortedPages
                    .Skip((page - 1) * postsPerPage)
                    .Take(postsPerPage)
                    .ToList();

                var contentHtml = $"<h1>{TermTitle(taxonomy, tag)}{(page > 1 ? $" — Page {page}" : "")}</h1>\n<ul>\n";
                foreach (var post in pagePosts)
                {
                    var dateDisplay = !string.IsNullOrEmpty(post.Date) ? $" ({post.Date})" : "";
                    contentHtml += $"  <li><a href=\"{post.Url}\">{post.Title}</a>{dateDisplay}</li>\n";
                }
                contentHtml += "</ul>\n";

                // Pagination nav
                if (totalPages > 1)
                {
                    var basePath = $"{BasePath}/{taxonomy.Name}/{Uri.EscapeDataString(tag)}";
                    var prevUrl = page > 1
                        ? (page == 2 ? $"{basePath}.html" : $"{basePath}/page/{page - 1}.html")
                        : "";
                    var nextUrl = page < totalPages ? $"{basePath}/page/{page + 1}.html" : "";

                    contentHtml += "<nav aria-label=\"Pagination\" style=\"margin-top: 1rem;\">\n";
                    contentHtml += "  <ul style=\"display: flex; justify-content: center; gap: 1rem; list-style: none; padding: 0;\">\n";
                    contentHtml += !string.IsNullOrEmpty(prevUrl)
                        ? $"    <li><a href=\"{prevUrl}\">&laquo; Previous</a></li>\n"
                        : "    <li><span aria-disabled=\"true\" style=\"opacity: 0.5;\">&laquo; Previous</span></li>\n";
                    contentHtml += $"    <li>Page {page} of {totalPages}</li>\n";
                    contentHtml += !string.IsNullOrEmpty(nextUrl)
                        ? $"    <li><a href=\"{nextUrl}\">Next &raquo;</a></li>\n"
                        : "    <li><span aria-disabled=\"true\" style=\"opacity: 0.5;\">Next &raquo;</span></li>\n";
                    contentHtml += "  </ul>\n</nav>\n";
                }

                contentHtml += $"<p><a href=\"{BasePath}/{taxonomy.Name}.html\">&larr; All {taxonomy.Name}</a></p>";

                var escapedTag = Uri.EscapeDataString(tag);
                var pageUrl = page == 1
                    ? $"{SiteBaseUrl.TrimEnd('/')}/{taxonomy.Name}/{escapedTag}.html"
                    : $"{SiteBaseUrl.TrimEnd('/')}/{taxonomy.Name}/{escapedTag}/page/{page}.html";

                var templateData = new
                {
                    site_title = SiteTitle,
                    page_title = page == 1 ? $"{taxonomy.Label}: {tag}" : $"{taxonomy.Label}: {tag} — Page {page}",
                    description = taxonomy.Name == "tags" ? $"Posts tagged with {tag}" : $"{taxonomy.Label}: {tag}",
                    keywords = tag,
                    author = "",
                    date = "",
                    iso_date = "",
                    og_type = "website",
                    schema_type = "WebPage",
                    content = contentHtml,
                    toc = "",
                    page_url = pageUrl,
                    canonical_url = pageUrl,
                    image_url = "",
                    base_path = BasePath,
                    menu,
                    tags = Array.Empty<object>()
                };

                var finalHtml = Render(DefaultLayout, templateData);

                if (page == 1)
                {
                    var outputFile = OutputDirectory / taxonomy.Name / $"{tag}.html";
                    outputFile.WriteAllText(finalHtml);
                    Information("Generated tag page: {File}", outputFile);
                }
                else
                {
                    var pageDir = OutputDirectory / taxonomy.Name / tag / "page";
                    pageDir.CreateDirectory();
                    var outputFile = pageDir / $"{page}.html";
                    outputFile.WriteAllText(finalHtml);
                    Information("Generated tag page {Tag} page {Page}: {File}", tag, page, outputFile);
                }
            }
        }
    }

    static string IndexTitle(Taxonomy taxonomy) => CultureInfo.InvariantCulture.TextInfo.ToTitleCase(taxonomy.Name);

    static string TermTitle(Taxonomy taxonomy, string term) =>
        taxonomy.Name == "tags" ? $"Posts tagged \"{term}\"" : $"{taxonomy.Label}: {term}";

    record TaggedPage
    {
        public required string Title { get; init; }
        public required string Url { get; init; }
        public required string Date { get; init; }
    }
}
