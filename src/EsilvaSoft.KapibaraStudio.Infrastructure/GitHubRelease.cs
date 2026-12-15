namespace EsilvaSoft.KapibaraStudio.Infrastructure;

internal sealed record GitHubRelease(string? TagName, bool Draft, bool Prerelease, string? HtmlUrl, GitHubAsset[]? Assets);
