using System.Security.Cryptography;
using EsilvaSoft.KapibaraStudio.Application;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;

internal sealed record SecretServicePromptResult(bool Dismissed, string? Item, string[]? Unlocked);
