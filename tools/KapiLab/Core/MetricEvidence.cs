using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;
internal sealed record MetricEvidence(string Id, double? Value, string? EvidenceRef, string? EvidencePointer, bool Qualified, string? EvidenceSha256);
