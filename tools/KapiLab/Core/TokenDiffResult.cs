using System.Security.Cryptography;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal sealed record TokenDiffResult(bool Matches, int ExpectedRecords, int ActualRecords,
    bool TokenizerIdentityMatches, bool Complete, IReadOnlyList<TokenRecordDifference> Differences);
