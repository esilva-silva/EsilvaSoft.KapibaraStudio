using System.Security.Cryptography;
using EsilvaSoft.KapibaraStudio.Application;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;

internal sealed record SecretServiceSession(string Path, byte[] PublicKey);
