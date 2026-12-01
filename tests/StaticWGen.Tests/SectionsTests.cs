using Nuke.Common.IO;
using StaticWGen.Core;

namespace StaticWGen.Tests;

// Hugo-style sections (output mirrors input/), section index pages, extra taxonomies, links checked from each page's folder.
public class SectionsTests
{
    [Fact]
    public void Build_MirrorsFolders_ListsSections_AndChecksLinksFromThePage()
    {
        var repo = (AbsolutePath)AppContext.BaseDirectory;
        while (!(repo / "StaticWGen.sln").FileExists())
            repo = repo.Parent;

        var root = (AbsolutePath)Path.Combine(Path.GetTempPath(), $"staticwgen-sections-{Guid.NewGuid():N}");
        try
        {
            (repo / "input").Copy(root / "input");
            (repo / "themes").Copy(root / "themes");
            Site NewSite() => new(root) { SiteTitle = "Test", SiteBaseUrl = "https://example.org/sub", Taxonomies = "categories", MinifyHtml = false };
            void Guide(string link) => (root / "input" / "docs" / "guide.md").WriteAllText(
                $"---\ntitle: Guide\ndescription: How to\ncategories: Tutorials\n---\n# Guide\n\nSee [about]({link}).\n");

            Guide("../about.html"); // relative to docs/, so it reaches the root about page
            NewSite().Build();

            var guide = (root / "output" / "docs" / "guide.html").ReadAllText();
            Assert.Contains("href=\"https://example.org/sub/docs/guide.html\"", guide); // canonical follows the folder
            Assert.Contains("href=\"/sub/docs/guide.html\"", (root / "output" / "docs" / "index.html").ReadAllText());
            Assert.Contains("href=\"/sub/posts/", (root / "output" / "posts" / "index.html").ReadAllText());
            Assert.Contains("/sub/docs/guide.html", (root / "output" / "categories" / "tutorials.html").ReadAllText());
            Assert.True((root / "output" / "categories.html").FileExists());
            Assert.Contains("https://example.org/sub/docs/guide.html", (root / "output" / "sitemap.xml").ReadAllText());

            Guide("about.html"); // output/about.html exists, but not docs/about.html: a broken link
            Assert.ThrowsAny<Exception>(() => NewSite().Build());
        }
        finally
        {
            root.DeleteDirectory();
        }
    }
}
