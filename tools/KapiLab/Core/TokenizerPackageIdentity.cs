using System.Security.Cryptography;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;


internal sealed record TokenizerPackageIdentity(string Family, string PromptFormat, string GenAiConfigSha256,
    string TokenizerSha256, string TokenizerConfigSha256, string AdapterConfigSha256);
