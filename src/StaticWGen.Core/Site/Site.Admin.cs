using System;
using System.Linq;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Nuke.Common.IO;

namespace StaticWGen.Core;

/// <summary>
/// `serve --admin`: Decap CMS at /admin/, editing input/ through Decap's local-backend protocol
/// (the decap-server API, answered here so no Node is needed). Saves land in input/ and the
/// watcher rebuilds the preview.
/// </summary>
public partial class Site
{
    /// <summary>Serve the Decap CMS content manager at /admin/ (dev server only).</summary>
    public bool Admin { get; set; }

    const string DecapVersion = "3.18.0";

    bool HandleAdmin(HttpListenerContext context)
    {
        switch (context.Request.Url!.AbsolutePath)
        {
            case "/admin":
                context.Response.Redirect("/admin/");
                return true;
            case "/admin/" or "/admin/index.html":
                Respond(context.Response, "text/html", $"""
                    <!doctype html>
                    <html lang="en">
                    <head>
                      <meta charset="utf-8">
                      <meta name="viewport" content="width=device-width, initial-scale=1">
                      <title>{WebUtility.HtmlEncode(SiteTitle)} · Content Manager</title>
                    </head>
                    <body>
                      <script src="https://unpkg.com/decap-cms@{DecapVersion}/dist/decap-cms.js"></script>
                    </body>
                    </html>
                    """);
                return true;
            case "/admin/config.yml":
                Respond(context.Response, "text/yaml", AdminConfig());
                return true;
            case "/api/v1":
                DecapApi(context);
                return true;
            default:
                return false;
        }
    }

    // Posts are date-prefixed files in input/posts/ (what the blog index lists), pages the rest of input/.
    string AdminConfig() => """
        backend:
          name: proxy
          proxy_url: http://localhost:PORT/api/v1
          branch: main
        site_url: http://localhost:PORT
        display_url: http://localhost:PORT
        media_folder: input/assets
        public_folder: /assets # root-relative: right from any folder, and base_path-aware
        collections:
          - name: posts
            label: Posts
            label_singular: Post
            folder: input/posts
            create: true
            slug: "{{fields.date}}-{{slug}}" # the date as typed: {{year}} etc. are UTC, a day early east of Greenwich
            sortable_fields: [date, title]
            fields:
              - { label: Title, name: title, widget: string }
              - { label: Date, name: date, widget: datetime, format: YYYY-MM-DD, date_format: YYYY-MM-DD, time_format: false }
              - { label: Draft, name: draft, widget: boolean, default: true, required: false }
              - { label: Description, name: description, widget: string, required: false }
              - { label: Author, name: author, widget: string, required: false }
              - { label: Keywords, name: keywords, widget: string, required: false, hint: "Comma-separated" }
              - { label: Image, name: image, widget: image, required: false }
              - { label: Body, name: body, widget: markdown }
          - name: pages
            label: Pages
            label_singular: Page
            folder: input
            create: true
            slug: "{{slug}}"
            fields:
              - { label: Title, name: title, widget: string }
              - { label: Description, name: description, widget: string, required: false }
              - { label: Author, name: author, widget: string, required: false }
              - { label: Keywords, name: keywords, widget: string, required: false, hint: "Comma-separated" }
              - { label: Image, name: image, widget: image, required: false }
              - { label: Body, name: body, widget: markdown }
        """.Replace("PORT", Port.ToString());

    void DecapApi(HttpListenerContext context)
    {
        var request = context.Request;
        var origin = request.Headers["Origin"];
        // The API writes files: only same-origin JSON calls. A cross-site page can neither send
        // application/json without a CORS preflight (never granted here) nor fake Origin.
        if (request.HttpMethod != "POST" || request.ContentType?.StartsWith("application/json") != true ||
            (origin is not null && origin != $"http://localhost:{Port}"))
        {
            context.Response.StatusCode = 403;
            return;
        }

        try
        {
            using var body = JsonDocument.Parse(request.InputStream);
            var action = body.RootElement.GetProperty("action").GetString();
            var p = body.RootElement.TryGetProperty("params", out var parameters) ? parameters : default;
            string Str(string name) => p.GetProperty(name).GetString()!;

            object? result = action switch
            {
                "info" => new { repo = RootDirectory.Name, publish_modes = new[] { "simple" }, type = "local_fs" },
                "entriesByFolder" => ListFiles(Str("folder"), Str("extension"), p.GetProperty("depth").GetInt32()).Select(Entry).ToList(),
                "entriesByFiles" => p.GetProperty("files").EnumerateArray().Select(f => Entry(f.GetProperty("path").GetString()!)).ToList(),
                "getEntry" => Entry(Str("path")),
                "persistEntry" => PersistEntry(p),
                "getMedia" => ListFiles(Str("mediaFolder"), "", 1).Select(MediaFile).ToList(),
                "getMediaFile" => MediaFile(Str("path")),
                "persistMedia" => PersistMedia(p.GetProperty("asset")),
                "deleteFile" => DeleteFiles([Str("path")]),
                "deleteFiles" => DeleteFiles(p.GetProperty("paths").EnumerateArray().Select(x => x.GetString()!).ToArray()),
                "getDeployPreview" => null,
                _ => throw new ArgumentException($"Unknown action {action}"),
            };
            Respond(context.Response, "application/json", JsonSerializer.Serialize(result));
        }
        catch (Exception ex)
        {
            context.Response.StatusCode = 422;
            Respond(context.Response, "application/json", JsonSerializer.Serialize(new { error = ex.Message }));
        }
    }

    object PersistEntry(JsonElement p)
    {
        // Decap 3 sends dataFiles; older clients (and decap-server's fallback) a single entry.
        var dataFiles = p.TryGetProperty("dataFiles", out var files) && files.ValueKind == JsonValueKind.Array
            ? files.EnumerateArray().ToList()
            : [p.GetProperty("entry")];
        foreach (var file in dataFiles)
        {
            var path = AdminPath(file.GetProperty("path").GetString()!);
            path.WriteAllText(file.GetProperty("raw").GetString()!);
            if (file.TryGetProperty("newPath", out var newPath) && newPath.GetString() is { Length: > 0 } target)
                path.Move(AdminPath(target));
        }
        if (p.TryGetProperty("assets", out var assets))
            foreach (var asset in assets.EnumerateArray())
                PersistMedia(asset);
        return new { message = "entry persisted" };
    }

    object PersistMedia(JsonElement asset)
    {
        var path = AdminPath(asset.GetProperty("path").GetString()!);
        path.Parent.CreateDirectory();
        File.WriteAllBytes(path, Convert.FromBase64String(asset.GetProperty("content").GetString()!));
        return MediaFile(asset.GetProperty("path").GetString()!);
    }

    object DeleteFiles(string[] paths)
    {
        foreach (var path in paths)
            AdminPath(path).DeleteFile();
        return new { message = $"deleted files {string.Join(", ", paths)}" };
    }

    object Entry(string path)
    {
        var file = AdminPath(path);
        return file.FileExists()
            ? new { data = file.ReadAllText(), file = new { path, id = Hash(File.ReadAllBytes(file)) } }
            : new { data = (string)null!, file = new { path, id = (string)null! } };
    }

    object MediaFile(string path)
    {
        var bytes = File.ReadAllBytes(AdminPath(path));
        return new { id = Hash(bytes), content = Convert.ToBase64String(bytes), encoding = "base64", path, name = Path.GetFileName(path) };
    }

    // Paths relative to the site root, `depth` levels deep, '/'-separated as Decap expects.
    string[] ListFiles(string folder, string extension, int depth)
    {
        var dir = AdminPath(folder);
        if (!dir.DirectoryExists())
            return [];
        return Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(RootDirectory, f).Replace('\\', '/'))
            .Where(f => extension == "" || f.EndsWith($".{extension}"))
            .Where(f => Path.GetRelativePath(dir, Path.Combine(RootDirectory, f)).Count(c => c is '/' or '\\') < depth)
            .ToArray();
    }

    // Trust boundary: the CMS only reads and writes inside input/.
    AbsolutePath AdminPath(string path)
    {
        var full = (AbsolutePath)Path.GetFullPath(path, RootDirectory);
        var relative = Path.GetRelativePath(InputDirectory, full);
        if (relative.StartsWith("..") || Path.IsPathRooted(relative))
            throw new ArgumentException($"'{path}' is outside input/.");
        return full;
    }

    static string Hash(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    static void Respond(HttpListenerResponse response, string contentType, string body)
    {
        var bytes = Encoding.UTF8.GetBytes(body);
        response.ContentType = $"{contentType}; charset=utf-8";
        response.ContentLength64 = bytes.Length;
        response.OutputStream.Write(bytes);
    }
}
