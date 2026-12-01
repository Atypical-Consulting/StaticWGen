using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HtmlAgilityPack;
using Nuke.Common;
using Nuke.Common.IO;
using SkiaSharp;
using static Serilog.Log;

namespace StaticWGen.Core;

public partial class Site
{
    public void OptimizeImages()
    {
        Information("Optimizing images...");

        var assetsDir = OutputDirectory / "assets";
        if (!assetsDir.DirectoryExists())
        {
            Information("No assets directory found. Skipping image optimization.");
            return;
        }

        var imageExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
        var imageFiles = assetsDir.GlobFiles("**/*")
            .Where(f => imageExtensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
            .ToList();

        if (imageFiles.Count == 0)
        {
            Information("No images found in assets. Skipping.");
            return;
        }

        long originalSize = 0;
        long optimizedSize = 0;
        var webpGenerated = 0;

        foreach (var file in imageFiles)
        {
            var ext = Path.GetExtension(file).ToLowerInvariant();
            originalSize += new FileInfo(file).Length;

            try
            {
                var image = SKBitmap.Decode(file.ToString())
                    ?? throw new InvalidOperationException("unsupported or corrupt image");

                // Resize if wider than max width
                if (image.Width > ImageMaxWidth)
                {
                    var height = (int)Math.Round(image.Height * (double)ImageMaxWidth / image.Width);
                    var resized = image.Resize(new SKImageInfo(ImageMaxWidth, height),
                        new SKSamplingOptions(SKCubicResampler.Mitchell));
                    image.Dispose();
                    image = resized;
                    Save(image, file, FormatFor(ext), ImageQuality);
                    Information("  Resized: {File} to {Width}px", file.Name, image.Width);
                }

                // Generate WebP variant
                if (GenerateWebP && ext != ".webp")
                {
                    var webpPath = Path.ChangeExtension(file, ".webp");
                    if (!File.Exists(webpPath))
                    {
                        Save(image, webpPath, SKEncodedImageFormat.Webp, ImageQuality);
                        webpGenerated++;
                    }
                }
                image.Dispose();

                optimizedSize += new FileInfo(file).Length;
            }
            catch (Exception ex)
            {
                Warning("Could not optimize {File}: {Message}", file.Name, ex.Message);
                optimizedSize += new FileInfo(file).Length;
            }
        }

        // Post-process HTML to add lazy loading and dimensions
        AddImageAttributes();

        if (originalSize > 0)
        {
            var reduction = (1.0 - (double)optimizedSize / originalSize) * 100;
            Information("Images optimized: {Count} files, {WebP} WebP generated", imageFiles.Count, webpGenerated);
            if (reduction > 0)
                Information("  Size: {Original} → {Optimized} ({Reduction:F1}% reduction)",
                    FormatBytes(originalSize), FormatBytes(optimizedSize), reduction);
        }
    }

    private void AddImageAttributes()
    {
        var htmlFiles = OutputDirectory.GlobFiles("**/*.html").ToList();

        foreach (var file in htmlFiles)
        {
            var content = file.ReadAllText();
            var doc = new HtmlDocument();
            doc.LoadHtml(content);
            var modified = false;

            var images = doc.DocumentNode.SelectNodes("//article//img[@src]");
            if (images == null) continue;

            foreach (var img in images)
            {
                // Add loading="lazy"
                if (img.GetAttributeValue("loading", null) == null)
                {
                    img.SetAttributeValue("loading", "lazy");
                    modified = true;
                }

                // Add decoding="async"
                if (img.GetAttributeValue("decoding", null) == null)
                {
                    img.SetAttributeValue("decoding", "async");
                    modified = true;
                }

                // Try to read image dimensions
                var src = img.GetAttributeValue("src", "");
                if (!string.IsNullOrEmpty(src) &&
                    img.GetAttributeValue("width", null) == null)
                {
                    var imgPath = src.StartsWith("/")
                        ? OutputDirectory / src.TrimStart('/')
                        : OutputDirectory / src;

                    if (imgPath.FileExists())
                    {
                        try
                        {
                            using var codec = SKCodec.Create(imgPath.ToString());
                            if (codec != null)
                            {
                                img.SetAttributeValue("width", codec.Info.Width.ToString());
                                img.SetAttributeValue("height", codec.Info.Height.ToString());
                                modified = true;
                            }
                        }
                        catch { /* skip if can't read dimensions */ }
                    }
                }

                // Serve the WebP variant to browsers that take it: <picture><source type="image/webp"><img></picture>
                // ponytail: one size per image; add width variants + srcset/sizes when pages need art direction.
                var webp = Path.ChangeExtension(src, ".webp");
                if (webp != src && img.ParentNode.Name != "picture" && !src.Contains("://") &&
                    (OutputDirectory / webp.TrimStart('/')).FileExists())
                {
                    var picture = HtmlNode.CreateNode($"<picture><source srcset=\"{webp}\" type=\"image/webp\"></picture>");
                    img.ParentNode.ReplaceChild(picture, img);
                    picture.AppendChild(img);
                    modified = true;
                }
            }

            if (modified)
            {
                using var writer = new StringWriter();
                doc.Save(writer);
                file.WriteAllText(writer.ToString());
            }
        }
    }

    private static SKEncodedImageFormat FormatFor(string ext) => ext switch
    {
        ".png" => SKEncodedImageFormat.Png,
        ".webp" => SKEncodedImageFormat.Webp,
        _ => SKEncodedImageFormat.Jpeg
    };

    private static void Save(SKBitmap image, string path, SKEncodedImageFormat format, int quality)
    {
        using var data = image.Encode(format, quality)
            ?? throw new InvalidOperationException($"could not encode {format}");
        File.WriteAllBytes(path, data.ToArray());
    }

}
