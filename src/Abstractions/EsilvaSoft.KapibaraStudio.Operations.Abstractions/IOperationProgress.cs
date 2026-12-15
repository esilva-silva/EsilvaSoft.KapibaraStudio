namespace EsilvaSoft.KapibaraStudio.Operations.Abstractions;

/// <summary>O consumidor informa progresso e observa o cancelamento. Quem iniciou a operação conserva seu ciclo de vida.</summary>
public interface IOperationProgress
{
    CancellationToken Token { get; }

    /// <summary>Informa unidades concluídas. Um total não positivo indica progresso indeterminado.</summary>
    void Report(long completed, long total);
}
