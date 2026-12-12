![StaticWGen banner](.github/banner.png)

# StaticWGen

<!-- portfolio-toc:start -->

## Table of Contents

- [Features](#features)
- [Architecture](#architecture)
- [Quick Start](#quick-start)
- [Configuration Reference](#configuration-reference)
- [Content Authoring Guide](#content-authoring-guide)
- [Build Targets Reference](#build-targets-reference)
- [Template Customization](#template-customization)
- [Content Transformers](#content-transformers)
- [Docker Deployment](#docker-deployment)
- [Tech Stack](#tech-stack)
- [Roadmap](#roadmap)
- [Contributing](#contributing)
- [License](#license)

<!-- portfolio-toc:end -->


[![CI](https://github.com/Atypical-Consulting/StaticWGen/actions/workflows/ci.yml/badge.svg)](https://github.com/Atypical-Consulting/StaticWGen/actions/workflows/ci.yml)
[![.NET](https://img.shields.io/badge/.NET-11.0-512BD4)](https://dotnet.microsoft.com/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)

A static website generator powered by .NET, [Markdig](https://github.com/xoofx/markdig), and [Pico CSS](https://picocss.com/). Write content in Markdown with YAML front-matter, and StaticWGen generates a complete static website with SEO metadata, syntax highlighting, diagrams, feeds, and more.

## Features

- **Markdown to HTML** — Convert `.md` files to styled HTML pages using Markdig
- **YAML Front-Matter** — Define page metadata (title, description, author, date, keywords, image)
- **Prism.js Syntax Highlighting** — Automatic code block highlighting for 200+ languages
- **Mermaid Diagrams** — Embed flowcharts, sequence diagrams, and more using fenced code blocks
- **Emoji Support** — Use `:emoji:` shortcodes in your content
- **LaTeX Mathematics** — Inline `\( ... \)` and display `\[ ... \]` math expressions
- **Table of Contents** — Auto-generated TOC for pages with 3+ headings, configurable depth
- **SEO Generation** — Open Graph, Twitter Cards, sitemap.xml, robots.txt, JSON-LD schema
- **Atom Feed** — Automatic `feed.xml` generation for blog content
- **Blog Index** — Paginated blog listing with configurable posts per page
- **Tagging System** — Tag index and per-tag pages from `keywords` metadata
- **Search Index** — Client-side search via generated `search-index.json`
- **Content Lifecycle** — Draft, scheduled, and archived content support
- **Internationalization** — Multi-language pages with hreflang links
- **Image Optimization** — Automatic resizing, WebP generation, lazy loading
- **HTML Minification** — Minify output HTML and fingerprint CSS/JS assets
- **Output Validation** — HTML structure, accessibility (WCAG), SEO, and link checking
- **Analytics Integration** — Plausible, Google Analytics (GA4), or custom scripts
- **Theme System** — Multiple themes with fallback to legacy template
- **Development Server** — Live-reload dev server with file watching
- **Scaffolding** — Quick-start commands for new posts, pages, and project init
- **Theme Switching** — Built-in light/dark/auto theme toggle
- **Docker Deployment** — One-command deployment with nginx
- **CI/CD** — GitHub Actions workflows for build, release, and GitHub Pages deployment

## Architecture

The generator is a library, `StaticWGen.Core`: a `Site` holds the settings and runs the pipeline. `build.cs` ([Isotope](https://github.com/Atypical-Consulting/Isotope), run with `dotnet run build.cs`) is a thin front-end over it.

```mermaid
graph LR
    A[input/*.md] --> B[GenerateHtml]
    B --> C[Blog index · Tag pages · Feed · robots.txt · Sitemap]
    C --> D[Copy theme CSS/JS + assets]
    D --> E[OptimizeImages]
    E --> F[OptimizeOutput]
    F --> G[GenerateSearchIndex]
    G --> H[Validate]
    H --> I[site.zip + build-report.json]
```

## Quick Start

### Prerequisites

- [.NET 11 SDK](https://dotnet.microsoft.com/download) (or later)

### The `staticwgen` CLI

The generator ships as a `dotnet tool` (until it is on NuGet, install it from a checkout):

```bash
dotnet pack src/StaticWGen.Cli -c Release -o ./nupkg
dotnet tool install -g StaticWGen --add-source ./nupkg

staticwgen new my-site --site-title "My Site"   # themes/, input/, staticwgen.yaml
cd my-site
staticwgen new-post "Hello world" --tags "dotnet, web"
staticwgen serve                                # http://localhost:3000, rebuilds on change
staticwgen serve --admin                        # + a no-code editor at /admin/
staticwgen build                                # output/ + site.zip, fails on validation errors
```

Every site setting is both an option and a key of `staticwgen.yaml` (`--site-base-url` / `site_base_url`, `--theme`, `--include-drafts`, `--minify-html false`, …); options override the file. `staticwgen --help` lists the commands.

#### AI agents: `staticwgen mcp`

`staticwgen mcp` serves the site as [Model Context Protocol](https://modelcontextprotocol.io) tools over stdio, so an agent (Claude Desktop, Claude Code, VS Code, …) can write and publish content:

| Tool | Does |
|---|---|
| `list_content` | Markdown files under `input/` with title, date and status (Published, Draft, Scheduled, Archived) |
| `read_page` / `write_page` | Read or create/replace a Markdown file (only `.md` inside `input/`) |
| `new_post` | A dated draft post |
| `build` | The full build with validation; returns the log, or the validation errors |
| `list_themes` | The themes, current one marked |

```bash
claude mcp add staticwgen -- staticwgen mcp --root /path/to/my-site
```

Other clients: command `staticwgen`, args `["mcp", "--root", "/path/to/my-site"]`.

The rest of this README uses `dotnet run build.cs -- <target>`, the [Isotope](https://github.com/Atypical-Consulting/Isotope) build of this repository, which takes the same settings as `--options`. Run `dotnet run build.cs` alone to list its targets.

### 1. Create your site from the template

StaticWGen is a GitHub template repository: click **Use this template → Create a new repository** (or run `gh repo create my-site --template Atypical-Consulting/StaticWGen --public --clone`). Your repository starts with a single commit and everything below works in it unchanged: CI derives the site URL and title from the repository name, and GitHub Pages deploys on every push to `dev` once you set **Settings → Pages → Source** to *GitHub Actions*.

Then make it yours:

```bash
rm -rf input CHANGELOG.md                                  # sample content and StaticWGen's own changelog
echo '{ ".": "0.0.0" }' > .release-please-manifest.json    # your first release will be v0.1.0
dotnet run build.cs -- init --title "My Site" --author "Me"             # fresh input/index.md, about.md, assets/
```

Set your default branch to `dev` (the workflows run on it), or rename `dev` in `.github/workflows/*.yml`. To pick up generator updates later: `git remote add upstream https://github.com/Atypical-Consulting/StaticWGen && git pull upstream dev --allow-unrelated-histories`.

Prefer a plain clone? `git clone https://github.com/Atypical-Consulting/StaticWGen.git` works the same way.

### 2. Build the website

```bash
dotnet run build.cs -- build-website \
  --site-base-url "http://localhost:8080" \
  --site-title "My Site"
```

The generated site is in the `output/` directory.

### 3. Development mode with live reload

```bash
dotnet run build.cs -- watch \
  --site-base-url "http://localhost:3000" \
  --site-title "My Site"
```

Open http://localhost:3000 in your browser. Changes to `input/` and the active theme are automatically rebuilt with live reload.

### 4. Serve statically (alternative)

```bash
cd output && python3 -m http.server 8080
```

### 5. Deploy with Docker (optional)

```bash
dotnet run build.cs -- deploy-docker-image \
  --site-base-url "http://localhost:8080" \
  --site-title "My Site" \
  --image-name my-site \
  --version-tag latest \
  --container-name my-site \
  --host-port 8080 \
  --container-port 80
```

## Configuration Reference

Every parameter is a command-line option in kebab case (`SiteTitle` is `--site-title`), or an `ISOTOPE_*` environment variable (`ISOTOPE_SITE_TITLE`), which a `.env` file can set (see `.env.example`). The command line wins.

### Core Parameters

| Parameter | Required | Default | Description |
|-----------|----------|---------|-------------|
| `SiteTitle` | No | `StaticWGen` | Title displayed in header, footer, and meta tags |
| `SiteBaseUrl` | No | `http://localhost:8080` | Base URL for absolute links, sitemap, and feed |
| `Theme` | No | `default` | Theme name (directory under `themes/`; the build fails if it does not exist) |
| `DefaultImageUrl` | No | `""` | Fallback Open Graph image URL |
| `IncludeDrafts` | No | `false` | Include draft and scheduled pages in output |
| `ContinueOnError` | No | `false` | Continue processing remaining files when one fails |

### Analytics Parameters

| Parameter | Required | Default | Description |
|-----------|----------|---------|-------------|
| `AnalyticsProvider` | No | `""` | Analytics provider: `plausible`, `google`, `custom`, or empty |
| `AnalyticsSiteId` | No | `""` | Domain (Plausible) or measurement ID (GA4) |
| `AnalyticsScriptUrl` | No | `""` | Custom analytics script URL |

### Feed Parameters

| Parameter | Required | Default | Description |
|-----------|----------|---------|-------------|
| `FeedTitle` | No | `SiteTitle` | Atom feed title |
| `FeedDescription` | No | `""` | Atom feed description |
| `FeedAuthor` | No | `""` | Default author for feed entries |

### Optimization Parameters

| Parameter | Required | Default | Description |
|-----------|----------|---------|-------------|
| `MinifyHtml` | No | `true` | Enable HTML minification |
| `FingerprintAssets` | No | `true` | Add content hashes to CSS/JS filenames |
| `ImageMaxWidth` | No | `1200` | Maximum image width in pixels |
| `ImageQuality` | No | `85` | Image compression quality (1-100) |
| `GenerateWebP` | No | `true` | Generate WebP variants of images |

### Development Parameters

| Parameter | Required | Default | Description |
|-----------|----------|---------|-------------|
| `Port` | No | `3000` | Port for the `watch` development server |

### Docker Parameters

| Parameter | Required | Default | Description |
|-----------|----------|---------|-------------|
| `ImageName` | No | `my-static-website` | Docker image name |
| `VersionTag` | No | `latest` | Docker image version tag |
| `ContainerName` | No | `my-static-website` | Docker container name |
| `HostPort` | No | `8080` | Host port for Docker container |
| `ContainerPort` | No | `80` | Container port (typically 80) |

### Scaffolding Parameters

| Parameter | Required | Default | Description |
|-----------|----------|---------|-------------|
| `Title` | No | `""` | Title for the new content |
| `Tags` | No | `""` | Comma-separated tags for the new content |
| `Author` | No | `""` | Author name for the new content |

Example `.env`:

```bash
ISOTOPE_SITE_TITLE=My Static Website
ISOTOPE_SITE_BASE_URL=http://localhost:8080
ISOTOPE_IMAGE_NAME=my-static-website
```

## Content Authoring Guide

### Creating pages

Add Markdown files to the `input/` directory. Each `.md` file becomes an HTML page at the same place: `input/about.md` → `about.html`, `input/docs/setup.md` → `docs/setup.html`. Blog posts are the date-prefixed files (`2026-03-01-my-post.md`), kept in `input/posts/` by convention; everything else is a page.

**Sections.** A folder with pages but no `index.md` gets an `index.html` listing them, newest first (`posts/index.html`, `docs/index.html`). Write the folder's `index.md` to replace it.

**Taxonomies.** `keywords` gives tag pages (`tags.html`, `tags/<tag>.html`). List more front-matter fields in `taxonomies` (`staticwgen.yaml`, or `--taxonomies "categories, series"`) and `categories: News, Releases` gives `categories.html` and `categories/news.html` the same way.

**Paths.** Links and images in Markdown resolve like on the web: `other.html` and `../assets/x.png` from the page's folder, `/assets/x.png` from the site root (prefixed with the site's sub-path when it has one, e.g. on GitHub Pages). The front-matter `image` follows the same rule and is made absolute for social cards. The build fails on any broken internal link.

### Editing without code: `staticwgen serve --admin`

`staticwgen serve --admin` adds a content manager ([Decap CMS](https://decapcms.org)) at `http://localhost:3000/admin/`: forms for posts and pages, a rich-text/Markdown editor, an image library on `input/assets/`. Saving writes the Markdown file and the preview rebuilds live. No Node, no account: StaticWGen answers Decap's local-backend API itself, for `input/` only and same-origin requests only. Commit and push as usual to publish.

### Scaffolding new content

```bash
# Create a new blog post (dated)
dotnet run build.cs -- new-post --title "My First Post" --tags "blog, intro" --author "Jane Doe"

# Create a new page
dotnet run build.cs -- new-page --title "About Us"

# Initialize a fresh project structure
dotnet run build.cs -- init
```

### YAML front-matter

Add metadata at the top of your Markdown files:

```markdown
---
title: "My Page Title"
description: "A brief description for SEO and social sharing"
author: "Your Name"
date: "2024-09-13"
keywords: "tag1, tag2, tag3"
image: "./assets/my-image.webp"
---

# Your Content Here
```

### Supported metadata fields

| Field | Purpose | Used in |
|-------|---------|---------|
| `title` | Page title | `<title>`, Open Graph, Twitter Card |
| `description` | Page description | `<meta>`, Open Graph, Twitter Card, feed |
| `author` | Author name | `<meta>`, feed entries |
| `date` | Publication date | Feed entries, tag pages, blog index |
| `keywords` | Comma-separated tags | Tag pages, `<meta>` keywords |
| `image` | Social sharing image URL | Open Graph, Twitter Card |
| `draft` | Mark as draft (`true`/`false`) | Excluded from build unless `--include-drafts` |
| `publishDate` | Scheduled publication date | Excluded until date is reached |
| `lang` | Language code (e.g., `fr`) | `<html lang>`, hreflang links |
| `translationOf` | Base page name for translations | Hreflang link generation |
| `menu` | Show in navigation (`true`/`false`) | Navigation menu |
| `noindex` | Prevent search indexing (`true`/`false`) | `<meta name="robots">` |
| `toc` | Table of contents (`true`/`false`/auto) | TOC generation |
| `toc_depth` | TOC heading depth (1-4) | Number of heading levels in TOC |
| `sitemap_changefreq` | Sitemap change frequency | `sitemap.xml` |
| `sitemap_priority` | Sitemap priority (0.0-1.0) | `sitemap.xml` |

### Content lifecycle

- **Published** — Default state; included in all builds
- **Draft** — Set `draft: true`; excluded unless `--include-drafts` is passed
- **Scheduled** — Set `publishDate` to a future date; excluded until that date
- **Archived** — Older content; built but excluded from navigation

### Internationalization

Create translation files with a language suffix (e.g., `about.fr.md`):

```markdown
---
title: "À propos"
lang: "fr"
translationOf: "about"
---

Contenu en français...
```

Translations are output to `output/{lang}/` subdirectories with automatic hreflang link generation.

### Markdown extensions

**Emoji** — Use shortcodes like `:smile:`, `:rocket:`, `:wave:`

**Mathematics** — Inline: `\( E = mc^2 \)`, Display: `\[ x = \frac{-b \pm \sqrt{b^2-4ac}}{2a} \]`

**Code blocks** — Use fenced code blocks with a language identifier:

````markdown
```csharp
Console.WriteLine("Hello!");
```
````

**Mermaid diagrams** — Use `mermaid` as the language:

````markdown
```mermaid
graph TD;
    A-->B;
    A-->C;
```
````

### Static assets

Place images and other assets in `input/assets/`. They are copied to `output/assets/` during build.

## Build Targets Reference

| Target | Description |
|--------|-------------|
| `restore`, `compile`, `test` | Restore, build (`--configuration`, default `Release`) and test the solution |
| `pack` | The `staticwgen` dotnet tool packages, in `artifacts/pkg/` |
| `build-website` | Validates the configuration, then generates, optimises, validates and zips the site (`Site.Build()`) |
| `watch` | Builds, then serves on port 3000 and rebuilds on change, with live reload |
| `new-post` | Scaffolds a new dated blog post (`--title`, `--tags`, `--author`) |
| `new-page` | Scaffolds a new page |
| `init` | Creates `input/index.md`, `input/about.md` and `input/assets/` |
| `build-docker-image` | Builds the nginx image with the site |
| `deploy-docker-image` | Runs that image locally |

`build-website` fails on a configuration error (missing title or URL, unknown theme) and on any `Validate` error (HTML structure, accessibility, SEO, broken internal links). Run any target with:

```bash
dotnet run build.cs -- <target> --site-base-url "..." --site-title "..."
```

## Template Customization

The HTML template uses [Scriban](https://github.com/scriban/scriban) syntax. The active template is `themes/{Theme}/template.html` (`default` unless `--theme` is set).

### Available template variables

| Variable | Type | Description |
|----------|------|-------------|
| `{{ site_title }}` | string | Site title from configuration |
| `{{ page_title }}` | string | Page title from front-matter or filename |
| `{{ description }}` | string | Page description |
| `{{ keywords }}` | string | Page keywords |
| `{{ author }}` | string | Page author |
| `{{ date }}` | string | Publication date |
| `{{ iso_date }}` | string | ISO 8601 formatted date |
| `{{ og_type }}` | string | Open Graph type (`article` or `website`) |
| `{{ schema_type }}` | string | JSON-LD schema type (`BlogPosting` or `WebPage`) |
| `{{ noindex }}` | bool | Whether to add noindex meta tag |
| `{{ content }}` | string | Rendered HTML content |
| `{{ toc }}` | string | Table of contents HTML |
| `{{ page_url }}` | string | Absolute URL of the page |
| `{{ canonical_url }}` | string | Canonical URL of the page |
| `{{ image_url }}` | string | Social sharing image URL |
| `{{ analytics_snippet }}` | string | Analytics script HTML |
| `{{ lang }}` | string | Page language code |
| `{{ hreflang_links }}` | list | Alternate language links (`.lang`, `.href`) |
| `{{ menu }}` | list | Navigation menu items (`.title`, `.url`): `data/menu.yaml` if the site has one, else every visible page |
| `{{ tags }}` | list | Page tags (`.name`, `.url`) |
| `{{ params }}` | map | Every front-matter field of the page, e.g. `{{ params.hero }}` (pages only) |
| `{{ data }}` | map | The site's `data/*.yaml`, `*.yml` and `*.json` files, by file name: `{{ data.social.twitter }}` |

### Theme system

Themes are stored in `themes/` with this structure:

```
themes/
├── default/        # Default theme
│   ├── template.html
│   ├── theme.yaml
│   ├── css/
│   └── js/
├── docs/           # Documentation theme
│   ├── template.html
│   └── theme.yaml
└── minimal/        # Minimal theme
    ├── template.html
    └── theme.yaml
```

Select a theme with `--theme <name>`. The build fails if `themes/<name>/` doesn't exist.

#### Layouts, partials and data

```
themes/my-theme/
├── template.html          # every page, unless a layout below applies; also blog and tag pages
├── layouts/
│   ├── post.html          # optional: date-prefixed posts
│   └── landing.html       # a page with `layout: landing` in its front-matter
└── partials/
    └── footer.html        # {{ include 'footer' }} from any template or layout
```

A page picks `layouts/<name>.html` with `layout: <name>` (the build fails if the theme has no such layout). Partials and layouts missing from a theme are taken from `themes/default/`, like assets. Site-wide content that isn't a page goes in `data/` at the site root: `data/menu.yaml` replaces the automatic menu.

```yaml
# data/menu.yaml
- { title: Home, url: index.html }
- { title: Blog, url: blog.html }
- { title: GitHub, url: "https://github.com/me" }
```

Images in Markdown that have a WebP variant (generated when `GenerateWebP` is on) are served through `<picture>`, with the original as the fallback, plus `width`/`height`, `loading="lazy"` and `decoding="async"`.

A theme only has to ship `template.html`: any `js/`, `css/` or `robots.txt` it doesn't provide is taken from `themes/default/`. Every theme is built and validated in CI.

| Theme | Layout | Search | Syntax highlighting | Dark mode |
|---|---|---|---|---|
| `default` | Editorial, top navigation | ✓ | Prism | Toggle (auto / light / dark) |
| `docs` | Sidebar navigation + table of contents | ✓ | Prism | Follows the OS |
| `minimal` | Single column, no CSS framework | — | Prism | Follows the OS |

### Default theme files

- `themes/default/template.html` — Main HTML template
- `themes/default/js/` — JavaScript files (theme switcher, Prism.js, modal)
- `themes/default/css/` — CSS files (Prism.js theme)

## Content Transformers

Content transformers post-process each page's HTML after Markdown rendering and before the theme template is applied. They power shortcodes that plain Markdown can't express.

### Built-in shortcodes

| Shortcode | Transformer | Output |
|---|---|---|
| `{{youtube:VIDEO_ID}}` | `YouTubeEmbedTransformer` (order 10) | Responsive privacy-enhanced (`youtube-nocookie.com`) embed |
| `{{alert:info\|warning\|danger\|success}}text{{/alert}}` | `AlertBoxTransformer` (order 20) | Styled `role="alert"` box |

### Writing your own

Add a class implementing `IContentTransformer` anywhere under `build/` (or in any app hosting `StaticWGen.Core`). It is discovered by reflection at build time, so there is nothing to register:

```csharp
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

/// {{kbd:Ctrl+C}} -> <kbd>Ctrl</kbd>+<kbd>C</kbd>
public class KbdTransformer : IContentTransformer
{
    public int Order => 30;            // lower runs first
    public string Name => "Keyboard";  // shown in the build log

    public string Transform(string html, Dictionary<string, string> metadata) =>
        Regex.Replace(html, @"\{\{kbd:([^}]+)\}\}", m =>
            string.Join("+", m.Groups[1].Value.Split('+').Select(k => $"<kbd>{k}</kbd>")));
}
```

- `html` is the rendered page body; `metadata` is the page's front-matter (keys are case-insensitive), so a transformer can opt pages in or out (e.g. `metadata.GetValueOrDefault("math") == "true"`).
- Transformers run in ascending `Order`; the build log lists them as `[order] Name` at startup.
- Markdown wraps a shortcode that sits alone on a line in `<p>…</p>`: match the optional wrapper (`(?:<p>)?…(?:</p>)?`) as the built-ins do, or a block element ends up inside a paragraph.
- The output is not sanitised: only transform content you control. If your transformer embeds a third-party host (iframe, script), add it to the CSP in `nginx-security-headers.conf`.

## Docker Deployment

StaticWGen uses a lightweight nginx Alpine image to serve the generated static files.

```bash
# Build and deploy in one step
dotnet run build.cs -- deploy-docker-image \
  --site-base-url "https://example.com" \
  --site-title "My Site" \
  --image-name my-site \
  --version-tag 1.0.0 \
  --container-name my-site \
  --host-port 8080 \
  --container-port 80
```

Or build the Docker image manually:

```bash
# Generate the site first
dotnet run build.cs -- build-website --site-base-url "https://example.com" --site-title "My Site"

# Build and run
docker build -t my-site .
docker run -d -p 8080:80 --name my-site my-site
```

<!-- portfolio-techstack:start -->

## Tech Stack

- **.NET 10**
- HtmlAgilityPack
- SkiaSharp
- WebMarkupMin.Core
- Markdig
- Isotope
- Scriban
- WebStoating.Markdig.Prism
- YamlDotNet

<!-- portfolio-techstack:end -->

## Roadmap

Planned work is tracked in the [open issues](https://github.com/Atypical-Consulting/StaticWGen/issues).

## Contributing

1. Fork the repository
2. Create a feature branch from `dev`
3. Make your changes
4. Ensure the build passes: `dotnet run build.cs -- build-website --site-base-url "http://localhost:8080" --site-title "Test"`
5. Submit a pull request to `dev`

### Project structure

```
StaticWGen/
├── input/              # Markdown source files
│   ├── assets/         # Static assets (images, etc.)
│   └── *.md            # Content pages
├── themes/             # Theme variants
│   ├── default/        # Default theme
│   ├── docs/           # Documentation theme
│   └── minimal/        # Minimal theme
├── src/StaticWGen.Core/ # The generator: Site/ (pipeline steps), Plugins/, Services/
├── tests/              # Test files
├── output/             # Generated site (git-ignored)
├── .github/workflows/  # CI/CD pipelines
├── .env.example        # Environment variables template
├── Dockerfile          # nginx deployment
├── nginx.conf          # nginx configuration
└── build.cs            # The build (Isotope): restore, compile, test, pack, and options → Site targets
```

## License

This project is licensed under the MIT License — see the [LICENSE](LICENSE) file for details.

<!-- portfolio-nugetkeep:start -->
---
Built by [Atypical Consulting](https://www.atypical.consulting). We also make
[NuGetKeep](https://nugetkeep.com/?utm_source=github-readme&utm_medium=readme&utm_campaign=launch-2026-07),
a self-hosted NuGet server with supply-chain quarantine.
<!-- portfolio-nugetkeep:end -->
