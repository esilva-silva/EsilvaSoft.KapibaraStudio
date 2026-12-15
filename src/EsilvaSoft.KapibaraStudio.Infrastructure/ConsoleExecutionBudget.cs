using EsilvaSoft.KapibaraStudio.Core;
using Jint;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;

/// <summary>One deadline per execution. Only its JavaScript worker accounts for replies and output.</summary>
internal sealed class ConsoleExecutionBudget : IDisposable
{
    private const int MaximumResultCharacters = 8_000_000;
    private readonly CancellationTokenSource _deadline;
    private readonly int _timeoutMs;
    private readonly Func<string, string, string> _localize;
    private long _retainedCharacters;
    private int _outputCharacters;

    internal static void Validate(ConsoleRequest request, Func<string, string, string> localize)
    {
        if (request.Script.Length > 1_000_000 || string.IsNullOrWhiteSpace(request.Database))
            throw new ArgumentException(localize("consoleDatabaseAndScriptLimit", "Informe banco e script de até 1 MB."));
        if (request.DocumentLimit is < 1 or > 1000 || request.TimeoutMs is < 1 or > 300000)
            throw new ArgumentException(localize("consoleDocumentLimit", "Limite: 1–1000 documentos; timeout: 1–300000 ms."));
    }

    internal ConsoleExecutionBudget(int timeoutMs, Func<string, string, string> localize, CancellationToken cancellationToken)
    {
        _localize = localize;
        _timeoutMs = timeoutMs;
        _deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _deadline.CancelAfter(timeoutMs);
    }

    internal CancellationToken Token => _deadline.Token;

    internal Engine CreateEngine() => new(options => options.LimitMemory(64_000_000).MaxStatements(1_000_000)
        .LimitRecursion(128).TimeoutInterval(TimeSpan.FromMilliseconds(_timeoutMs)).CancellationToken(Token));

    internal bool ShouldRetainReply(string method, int length)
    {
        if (length > MaximumResultCharacters)
            throw new InvalidOperationException(_localize("consoleResultTooLarge", "Resultado excede 8 MB."));
        if (method is not ("find" or "findOne" or "aggregate") || _retainedCharacters + length > MaximumResultCharacters)
            return false;
        _retainedCharacters += length;
        return true;
    }

    internal void AccountOutput(int length, int previousResults)
    {
        _outputCharacters += length;
        if (_outputCharacters > MaximumResultCharacters || previousResults >= 100)
            throw new InvalidOperationException(_localize("consoleOutputLimit", "Saída limitada a 100 resultados / 8 MB."));
    }

    internal void CheckMessage(int previousLength, int length)
    {
        if (previousLength + length > 1_000_000)
            throw new InvalidOperationException(_localize("consoleMessagesTooLarge", "Mensagens excedem 1 MB."));
    }

    public void Dispose() => _deadline.Dispose();
}
