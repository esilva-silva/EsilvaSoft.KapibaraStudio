using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Tests;
internal sealed record Expected(bool Valid, string? ToolName, string? ArgumentsJson, string? ErrorCode);
