using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Operations.Abstractions;
using EsilvaSoft.KapibaraStudio.SystemAdapters;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;
internal sealed record GitHubAsset(string? Name, long Size, string? BrowserDownloadUrl, string? Digest);
