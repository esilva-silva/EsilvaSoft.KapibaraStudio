using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using System.Text.Json.Serialization;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal sealed record ModelInspectionReport(string Schema, IReadOnlyList<ModelInspection> Models);
