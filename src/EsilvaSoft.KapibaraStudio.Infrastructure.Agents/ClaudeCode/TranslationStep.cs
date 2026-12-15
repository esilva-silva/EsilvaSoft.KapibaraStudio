using System.Globalization;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.ClaudeCode;


internal readonly record struct TranslationStep(TranslationKind Kind, string? ErrorCode = null)
{
    public static TranslationStep Continue { get; } = new(TranslationKind.Continue);

    public static TranslationStep Invalid { get; } = new(TranslationKind.Invalid);

    public static TranslationStep Abort(string code) => new(TranslationKind.Abort, code);
}
