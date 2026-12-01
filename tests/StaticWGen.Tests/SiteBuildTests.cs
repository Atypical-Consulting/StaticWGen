using Nuke.Common.IO;
using StaticWGen.Core;

namespace StaticWGen.Tests;

public class SiteBuildTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)] // drafts must be listed (blog, tags) wherever their own page links to
    public void Build_GeneratesTheSampleSite_OutsideTheRepository(bool includeDrafts)
    {
        var repo = (AbsolutePath)AppContext.BaseDirectory;
        while (!(repo / "StaticWGen.sln").FileExists())
            repo = repo.Parent;

        var root = (AbsolutePath)Path.Combine(Path.GetTempPath(), $"staticwgen-{Guid.NewGuid():N}");
        try
        {
            (repo / "input").Copy(root / "input");
            (repo / "themes").Copy(root / "themes");

            new Site(root) { SiteTitle = "Test", SiteBaseUrl = "https://example.org/sub", IncludeDrafts = includeDrafts }.Build();

            foreach (var file in new[] { "index.html", "blog.html", "tags.html", "feed.xml", "sitemap.xml", "robots.txt", "search-index.json" })
                Assert.True((root / "output" / file).FileExists(), $"missing output/{file}");
            Assert.Contains("https://example.org/sub/about.html", (root / "output" / "sitemap.xml").ReadAllText());
            Assert.True((root / "site.zip").FileExists());
        }
        finally
        {
            root.DeleteDirectory();
        }
    }

    [Fact]
    public void Build_ServesWebPVariants_ThroughPictureElements()
    {
        var repo = (AbsolutePath)AppContext.BaseDirectory;
        while (!(repo / "StaticWGen.sln").FileExists())
            repo = repo.Parent;

        var root = (AbsolutePath)Path.Combine(Path.GetTempPath(), $"staticwgen-{Guid.NewGuid():N}");
        try
        {
            (repo / "input").Copy(root / "input");
            (repo / "themes").Copy(root / "themes");
            using (var bitmap = new SkiaSharp.SKBitmap(40, 20))
            using (var png = bitmap.Encode(SkiaSharp.SKEncodedImageFormat.Png, 100))
                File.WriteAllBytes(root / "input" / "assets" / "photo.png", png.ToArray());
            (root / "input" / "gallery.md").WriteAllText("---\ntitle: Gallery\ndescription: Photos\n---\n# Gallery\n\n![A photo](./assets/photo.png)\n");

            new Site(root) { SiteTitle = "Test", SiteBaseUrl = "https://example.org", MinifyHtml = false }.Build();

            var html = (root / "output" / "gallery.html").ReadAllText();
            Assert.Contains("<picture><source srcset=\"./assets/photo.webp\" type=\"image/webp\">", html);
            Assert.Contains("width=\"40\"", html);
            Assert.True((root / "output" / "assets" / "photo.webp").FileExists());
        }
        finally
        {
            root.DeleteDirectory();
        }
    }
}
