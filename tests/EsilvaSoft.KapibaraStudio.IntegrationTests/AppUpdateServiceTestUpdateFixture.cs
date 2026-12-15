using System.Buffers.Binary;
using System.Formats.Tar;
using System.IO.Compression;
using System.Net;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.SystemAdapters;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed class AppUpdateServiceTestUpdateFixture : IDisposable
{
    internal const string WindowsExecutable = "EsilvaSoft.SlopStudio.Desktop.exe";
    internal const string LinuxExecutable = "EsilvaSoft.SlopStudio.Desktop";
    public static readonly Uri Api = new("https://api.test/repos/slop/releases");
    public static readonly Uri PrimaryApi = new("https://api.test/repos/kapibara/releases");
    private readonly SyntheticDirectory _root = new();
    public AppUpdateServiceTestUpdateFixture() => Directory.CreateDirectory(Target);
    public string Target => Path.Combine(_root.Path, "app");
    public string Updates => Path.Combine(_root.Path, "updates");
    public Dictionary<string, Func<HttpResponseMessage>> Routes { get; } = [];
    public List<string> Requests { get; } = [];

    public AppUpdateOptions Options(string rid = "win-x64") => new(AppUpdateAvailability.Supported, AppVersion.Parse("0.5.0"), rid, Target,
        rid.StartsWith("win-", StringComparison.Ordinal) ? WindowsExecutable : LinuxExecutable, Updates, Api);

    public GitHubAppUpdateService Service(AppUpdateOptions options) => new(options, new LocalAppUpdateStorage(), new AppUpdateServiceTestRouteHandler(this));

    public void PublishRelease(string tag, string rid, byte[] package, string? digest = null, Uri? api = null, bool kapibara = false)
    {
        var version = AppVersion.Parse(tag);
        var names = AppUpdateSelector.GetAssetNames(version, rid);
        var name = kapibara ? names[0] : names[1];
        var url = $"https://downloads.test/{tag}/{name}";
        Routes[url] = () => new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(package) };
        var json = JsonSerializer.Serialize(new[]
        {
            new
            {
                tag_name = tag, draft = false, prerelease = version.IsPrerelease, html_url = $"https://github.test/releases/{tag}",
                assets = new[] { new { name, size = package.LongLength, browser_download_url = url, digest = digest ?? "sha256:" + Convert.ToHexStringLower(SHA256.HashData(package)) } }
            }
        });
        Routes[(api ?? Api).AbsoluteUri] = () => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
    }

    public void Dispose() => _root.Dispose();
}
