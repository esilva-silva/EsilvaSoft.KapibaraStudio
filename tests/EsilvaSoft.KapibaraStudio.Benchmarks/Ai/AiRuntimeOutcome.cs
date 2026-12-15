using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.AiContext;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Facts;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Benchmarks.Ai;


/// <summary>Em qual fase um caso falhou, quando falhou.</summary>
public enum AiRuntimeOutcome
{
    /// <summary>O caso produziu texto e medições.</summary>
    Generated,

    /// <summary>O contexto mínimo não coube no orçamento; o modelo não chegou a ser chamado.</summary>
    BudgetExhausted,

    /// <summary>O serviço de modelo recusou (pacote, capacidade, cooldown, janela) ou a geração falhou.</summary>
    Refused,

    /// <summary>A geração terminou sem nenhum token.</summary>
    Empty
}
