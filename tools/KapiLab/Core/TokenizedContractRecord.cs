using System.Security.Cryptography;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal sealed record TokenizedContractRecord(string Schema, string Id, string Contract, string ModelPrefixSha256,
    string SuffixSha256, int ContextTokens, TokenizerPackageIdentity Tokenizer, IReadOnlyList<int> TokenIds,
    int? RequestedContextTokens = null, int? CompletionTokens = null);
