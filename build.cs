#:package Isotope.DotNet@0.3.0
#:package Serilog.Sinks.Console@6.1.1
#:project src/StaticWGen.Core/StaticWGen.Core.csproj
// StaticWGen.Core serializes JSON by reflection, which a file-based app turns off with its default Native AOT.
#:property PublishAot=false
// The repository's build (docs/adr/0039): `dotnet run build.cs -- <targets> [--options]`, no target lists them.
// Site targets are a thin front-end over StaticWGen.Core: each option maps onto a `Site` property, and
// every option also reads ISOTOPE_<NAME> (e.g. ISOTOPE_SITE_BASE_URL), which a .env file can set.
using Isotope;
using Serilog;
using StaticWGen.Core;

Log.Logger = new LoggerConfiguration().WriteTo.Console(outputTemplate: "{Message:lj}{NewLine}{Exception}").CreateLogger();
LoadDotEnv(); // before the options are read
return await new RepoBuild(args).Run();

// KEY=VALUE pairs from .env into the environment (existing variables win).
static void LoadDotEnv()
{
    if (!File.Exists(".env"))
        return;

    foreach (var line in File.ReadAllLines(".env"))
    {
        var trimmed = line.Trim();
        var eq = trimmed.IndexOf('=');
        if (trimmed.StartsWith('#') || eq <= 0)
            continue;

        var key = trimmed[..eq].Trim();
        var value = trimmed[(eq + 1)..].Trim();
        if (value.Length >= 2 && (value[0] == '"' || value[0] == '\'') && value[^1] == value[0])
            value = value[1..^1];

        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(key)))
            Environment.SetEnvironmentVariable(key, value);
    }
}

partial class RepoBuild(string[] args) : IsotopeBuild(args)
{
    string Configuration => Option("Release");

    // --- the code: restore, compile, test, pack ---

    [Target]
    Cmd Restore() => DotNet.Restore();

    [Target, After(nameof(Restore))]
    Cmd Compile() => DotNet.Build(configuration: Configuration, noRestore: true);

    [Target, After(nameof(Compile))]
    Cmd Test() => DotNet.Test(configuration: Configuration, noBuild: true);

    // Builds its own: the tool is one package per runtime (ToolPackageRuntimeIdentifiers), each a build
    // Compile does not make, so --no-build cannot work here.
    [Target]
    Cmd Pack() => DotNet.Pack("src/StaticWGen.Cli", Configuration, output: "artifacts/pkg");

    // --- the site in input/: build, watch, new content ---

    string SiteTitle => Option("StaticWGen");
    string SiteBaseUrl => Option("http://localhost:8080");
    string Theme => Option("default");                  // a directory under themes/
    string DefaultImageUrl => Option("");               // default image for social sharing
    string AnalyticsProvider => Option("");             // plausible, google, custom, or empty to disable
    string AnalyticsSiteId => Option("");
    string AnalyticsScriptUrl => Option("");
    string IncludeDrafts => Option("false");
    string ContinueOnError => Option("false");          // keep going when one file fails
    string Taxonomies => Option("");                    // besides tags, comma-separated (e.g. categories)
    string FeedTitle => Option("");                     // defaults to the site title
    string FeedDescription => Option("");
    string FeedAuthor => Option("");
    string ImageMaxWidth => Option("1200");
    string ImageQuality => Option("85");
    string GenerateWebP => Option("true");
    string MinifyHtml => Option("true");
    string FingerprintAssets => Option("true");
    string Port => Option("3000");                      // for watch

    string Title => Option("");                         // new-post, new-page, init
    string Tags => Option("");                          // comma-separated
    string Author => Option("");

    Site Site => new(Directory.GetCurrentDirectory())
    {
        SiteTitle = SiteTitle,
        SiteBaseUrl = SiteBaseUrl,
        Theme = Theme,
        DefaultImageUrl = DefaultImageUrl,
        AnalyticsProvider = AnalyticsProvider,
        AnalyticsSiteId = AnalyticsSiteId,
        AnalyticsScriptUrl = AnalyticsScriptUrl,
        IncludeDrafts = bool.Parse(IncludeDrafts),
        ContinueOnError = bool.Parse(ContinueOnError),
        Taxonomies = Taxonomies,
        FeedTitle = FeedTitle,
        FeedDescription = FeedDescription,
        FeedAuthor = FeedAuthor,
        ImageMaxWidth = int.Parse(ImageMaxWidth),
        ImageQuality = int.Parse(ImageQuality),
        GenerateWebP = bool.Parse(GenerateWebP),
        MinifyHtml = bool.Parse(MinifyHtml),
        FingerprintAssets = bool.Parse(FingerprintAssets),
        Port = int.Parse(Port),
    };

    [Target]
    Step BuildWebsite() => Do(() => Site.Build());

    [Target]
    Step Watch() => Do(() =>
    {
        var site = Site;
        site.Build();
        site.Watch();
    });

    [Target]
    Step NewPost() => Do(() => Site.NewPost(Title, Tags, Author));

    [Target]
    Step NewPage() => Do(() => Site.NewPage(Title, Tags, Author));

    [Target]
    Step Init() => Do(() => Site.Init(Title, Author));

    // --- the site as an nginx image ---

    string ImageName => Option("my-static-website");
    string VersionTag => Option("latest");
    string ContainerName => Option("my-static-website");
    string HostPort => Option("8080");
    string ContainerPort => Option("80");

    [Target, After(nameof(BuildWebsite))]
    Cmd BuildDockerImage() => new("docker", "build", "--tag", $"{ImageName}:{VersionTag}", ".");

    [Target, After(nameof(BuildDockerImage))]
    async Task<Step> DeployDockerImage(CancellationToken ct)
    {
        // Replaces the container of a previous deploy; when there is none, docker fails and that is fine.
        await Sh.Run("docker", ["rm", "--force", ContainerName], ct, output: TextWriter.Null);
        return await Sh.Run("docker", ["run", "--detach", "--publish", $"{HostPort}:{ContainerPort}",
            "--name", ContainerName, $"{ImageName}:{VersionTag}"], ct);
    }

    // Site throws on a validation failure: report it as a failed check, not a crash.
    static Step Do(Action work)
    {
        try
        {
            work();
            return new Ok();
        }
        catch (Exception ex)
        {
            return new CheckFailed(ex.Message);
        }
    }
}
