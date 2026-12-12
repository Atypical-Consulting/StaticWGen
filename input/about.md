---
title: "About"
description: "Learn about the architecture, features, and philosophy behind StaticWGen."
author: "Philippe Matray"
date: "2024-09-13"
keywords: "about, architecture, features, isotope, markdig, pico css, static site generator"
image: "/assets/logo-wgen.webp"
lang: en
translationOf: about
---
# About StaticWGen

StaticWGen is a static website generator built entirely on the .NET stack. It was created to prove that you don't need a JavaScript toolchain to build modern, feature-rich static websites.

## Architecture

The build pipeline lives in the `StaticWGen.Core` library and follows a clear, composable design:

```mermaid
flowchart TB
    subgraph Input
        MD[Markdown + YAML Front Matter]
        TPL[Scriban Template]
        ASSETS[CSS / JS / Images]
    end
    subgraph Pipeline
        PARSE[Parse & Extract Metadata]
        FILTER[Filter: Draft / Scheduled / Archived]
        RENDER[Render HTML via Scriban]
        TAGS[Generate Tag Pages]
        BLOG[Generate Blog Index]
        SEARCH[Build Search Index]
        SEO[Sitemap + Robots + Feed]
    end
    subgraph Output
        HTML[Static HTML Files]
        JSON[search-index.json]
        XML[sitemap.xml + feed.xml]
    end
    MD --> PARSE --> FILTER --> RENDER --> HTML
    TPL --> RENDER
    ASSETS --> HTML
    RENDER --> TAGS --> HTML
    RENDER --> BLOG --> HTML
    RENDER --> SEARCH --> JSON
    RENDER --> SEO --> XML
```

## The Build System

The build is a single C# file, `build.cs`, run with `dotnet run build.cs -- <target>`. Each target is a thin front-end over the `Site` class of `StaticWGen.Core`, so the same pipeline also runs from the `staticwgen` CLI tool:

```csharp
// build.cs: every [Target] method is a target, named in kebab case
[Target]
Step BuildWebsite() => Do(() => Site.Build());   // dotnet run build.cs -- build-website

[Target]
Step Watch() => Do(() =>                          // dotnet run build.cs -- watch
{
    var site = Site;
    site.Build();
    site.Watch();
});

[Target, After(nameof(BuildWebsite))]             // runs build-website first
Cmd BuildDockerImage() => new("docker", "build", "--tag", $"{ImageName}:{VersionTag}", ".");
```

Options such as `--site-title` or `--theme` can also be set as `ISOTOPE_*` environment variables or in a `.env` file.

## Markdown Extensions

StaticWGen uses Markdig with a carefully chosen set of extensions:

- **YAML Front Matter** --- title, description, author, date, tags, and custom metadata
- **Syntax Highlighting** --- 200+ languages powered by Prism.js
- **Mermaid Diagrams** --- flowcharts, sequence diagrams, state machines, and more
- **LaTeX Mathematics** --- both inline \( E = mc^2 \) and display mode
- **Emoji** --- write `:rocket:` and get :rocket:
- **SmartyPants** --- proper typographic quotes and dashes
- **Tables, Footnotes, Task Lists** --- all the essentials

## Content Lifecycle

Every piece of content goes through a lifecycle:

| Status | Behavior |
|--------|----------|
| **Published** | Visible on the site, included in feeds and search |
| **Draft** | Hidden unless built with `--include-drafts` |
| **Scheduled** | Auto-publishes when `publishDate` arrives |
| **Archived** | Accessible by URL but excluded from navigation |

## SEO & Discoverability

Generated pages include everything modern search engines expect:

- Canonical URLs and Open Graph metadata
- Twitter Card tags for rich social previews
- JSON-LD structured data (Article / BlogPosting schema)
- XML Sitemap for crawlers
- Atom feed for RSS readers
- Hreflang links for multilingual content

## Philosophy

1. **Content first** --- Markdown is the source of truth
2. **No magic** --- every build step is explicit C# code
3. **Minimal dependencies** --- Pico CSS + vanilla JS, no frameworks
4. **Deploy anywhere** --- Docker, GitHub Pages, S3, or `cp -r output/ /var/www`
