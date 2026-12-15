using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;
internal sealed record GateDefinition(string Id, string Owner, string MetricId, string Operator, double Threshold, bool Required);
