using System.Runtime.InteropServices;

namespace EsilvaSoft.KapibaraStudio.Benchmarks.Ai;

/// <summary>
/// Identificação da máquina e do runtime em que a medição rodou. Sem isso um número de latência não é comparável com
/// nada e o relatório não deve ser aceito.
/// </summary>
public sealed record AiEvaluationEnvironment
{
    /// <summary>Sistema operacional relatado pelo runtime.</summary>
    public required string OperatingSystem { get; init; }

    /// <summary>Arquitetura do processo.</summary>
    public required string Architecture { get; init; }

    /// <summary>Processadores lógicos visíveis.</summary>
    public required int LogicalProcessors { get; init; }

    /// <summary>Versão do runtime .NET.</summary>
    public required string Runtime { get; init; }

    /// <summary>Verdadeiro em GC de servidor; muda materialmente o custo de alocação medido.</summary>
    public required bool ServerGarbageCollection { get; init; }

    /// <summary>Verdadeiro quando um depurador estava anexado — medição suspeita.</summary>
    public required bool DebuggerAttached { get; init; }

    /// <summary>Configuração de compilação; <c>Debug</c> invalida qualquer conclusão de performance.</summary>
    public required string Configuration { get; init; }

    /// <summary>Lê o ambiente corrente.</summary>
    public static AiEvaluationEnvironment Current() => new()
    {
        OperatingSystem = RuntimeInformation.OSDescription,
        Architecture = RuntimeInformation.ProcessArchitecture.ToString(),
        LogicalProcessors = Environment.ProcessorCount,
        Runtime = RuntimeInformation.FrameworkDescription,
        ServerGarbageCollection = System.Runtime.GCSettings.IsServerGC,
        DebuggerAttached = System.Diagnostics.Debugger.IsAttached,
#if DEBUG
        Configuration = "Debug"
#else
        Configuration = "Release"
#endif
    };
}
