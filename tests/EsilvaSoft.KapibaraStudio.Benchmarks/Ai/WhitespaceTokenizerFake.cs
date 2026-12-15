using EsilvaSoft.KapibaraStudio.Infrastructure;
using System.Runtime.CompilerServices;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.SystemAdapters;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.Benchmarks.Ai;

/// <summary>Tokenizador por espaços: barato, determinístico e suficiente para o orçamento do instrumento.</summary>
internal sealed class WhitespaceTokenizerFake : ITokenizer
{
    public IReadOnlyList<int> Encode(string text) =>
        [.. (text ?? "").Split(' ', '\n', '\r', '\t').Where(part => part.Length > 0).Select(part => part.Length)];

    public string Decode(IEnumerable<int> tokens) => string.Join(' ', tokens ?? []);
}
