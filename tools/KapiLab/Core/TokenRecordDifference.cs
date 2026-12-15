using System.Security.Cryptography;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal sealed record TokenRecordDifference(string Id, IReadOnlyList<string> Fields);
