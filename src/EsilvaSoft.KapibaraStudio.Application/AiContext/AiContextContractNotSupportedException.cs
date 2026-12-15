using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Application.AiContext;

/// <summary>A model package asked for a prompt contract this build cannot serialize.</summary>
public sealed class AiContextContractNotSupportedException : InvalidOperationException
{
    public AiContextContractNotSupportedException() { }
    public AiContextContractNotSupportedException(string message) : base(message) { }
    public AiContextContractNotSupportedException(string message, Exception? innerException) : base(message, innerException) { }
    public AiContextContractNotSupportedException(string declaredContract, IReadOnlyList<string> supported)
        : base(Format(declaredContract, supported)) => DeclaredContract = declaredContract;

    /// <summary>The identifier declared by the package; empty when the exception was built without one.</summary>
    public string DeclaredContract { get; } = "";

    private static string Format(string declaredContract, IReadOnlyList<string> supported)
        => $"Contrato de contexto não implementado por esta versão: '{declaredContract}'. Implementados: {string.Join(", ", supported)}.";
}
