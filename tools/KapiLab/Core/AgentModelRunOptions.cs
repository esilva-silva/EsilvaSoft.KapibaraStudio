namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

/// <summary>
/// Opções de medição da rodada. Sementes repetem cada tarefa uma vez por semente; <see cref="Thinking"/> nulo mantém o
/// padrão do pacote e da tarefa, verdadeiro ou falso forçam o modo; o orçamento, quando informado, vale para todas as tarefas.
/// <see cref="ModelReasons"/> falso (pacote com reasoning.supported=false) não envia escolha de raciocínio: o runtime já
/// fecha o bloco de pensamento vazio com o sufixo do pacote em todo passo.
/// </summary>
internal sealed record AgentModelRunOptions(IReadOnlyList<int> Seeds, bool? Thinking, int? ThinkBudgetTokens, bool ModelReasons = true)
{
    public static AgentModelRunOptions Default { get; } = new([], null, null);
}
