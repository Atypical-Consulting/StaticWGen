using Nuke.Common.IO;
using StaticWGen.Core;

namespace StaticWGen.Tests;

// Hugo-style theming: layouts per page and for posts, partials, data/ files, a data-defined menu.
public class ThemeFeaturesTests
{
    [Fact]
    public void Pages_UseLayoutsPartialsDataAndMenu()
    {
        var root = (AbsolutePath)Path.Combine(Path.GetTempPath(), $"staticwgen-theme-{Guid.NewGuid():N}");
        try
        {
            var theme = root / "themes" / "custom";
            (theme / "template.html").WriteAllText("PAGE {{ page_title }} {{ include 'footer' }} {{ for item in menu }}[{{ item.title }}]{{ end }}");
            (theme / "layouts" / "post.html").WriteAllText("POST {{ page_title }} {{ include 'footer' }}");
            (theme / "layouts" / "landing.html").WriteAllText("LANDING {{ params.hero }}");
            (theme / "partials" / "footer.html").WriteAllText("by {{ data.social.handle }}");
            (root / "data" / "social.yaml").WriteAllText("handle: '@me'\n");
            (root / "data" / "menu.yaml").WriteAllText("- { title: Home, url: index.html }\n- { title: Docs, url: docs.html }\n");
            (root / "input" / "about.md").WriteAllText("---\ntitle: About\n---\nHi");
            (root / "input" / "index.md").WriteAllText("---\ntitle: Home\nlayout: landing\nhero: Big hero\n---\nHi");
            (root / "input" / "posts" / "2026-01-01-first.md").WriteAllText("---\ntitle: First\ndate: 2026-01-01\n---\nHi");

            new Site(root) { SiteTitle = "T", SiteBaseUrl = "https://example.org", Theme = "custom" }.GenerateHtml();

            Assert.Equal("PAGE About by @me [Home][Docs]", (root / "output" / "about.html").ReadAllText().ReplaceLineEndings(""));
            Assert.Equal("POST First by @me", (root / "output" / "posts" / "2026-01-01-first.html").ReadAllText().ReplaceLineEndings(""));
            Assert.Equal("LANDING Big hero", (root / "output" / "index.html").ReadAllText().ReplaceLineEndings(""));

            (root / "input" / "about.md").WriteAllText("---\ntitle: About\nlayout: nope\n---\nHi");
            Assert.ThrowsAny<Exception>(() => new Site(root) { SiteTitle = "T", SiteBaseUrl = "https://example.org", Theme = "custom" }.GenerateHtml());
        }
        finally
        {
            root.DeleteDirectory();
        }
    }
}
