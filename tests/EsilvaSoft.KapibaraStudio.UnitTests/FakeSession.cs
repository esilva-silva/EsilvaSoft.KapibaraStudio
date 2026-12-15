using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class FakeSession : IConsoleDatabaseSessionFactory, IConsoleDatabaseSession
{
    public List<ConsoleOperation> Operations { get; } = [];
    public Action? Before { get; set; }
    public Func<CancellationToken, Task>? Wait { get; set; }
    public Func<ConsoleOperation, string>? Reply { get; set; }
    public Exception? CreateFailure { get; set; }
    public IConsoleDatabaseSession Create(IReadOnlyList<ConnectionProfile> resolvedProfiles, int documentLimit, int timeoutMs) =>
        CreateFailure is { } exception ? throw exception : this;
    public async Task<string> ExecuteAsync(ConsoleOperation operation, CancellationToken cancellationToken)
    {
        Operations.Add(operation); Before?.Invoke();
        if (Wait is not null) await Wait(cancellationToken);
        if (Reply is not null) return Reply(operation);
        return operation.Method switch {
            "find" or "aggregate" => """{"value":[{"_id":{"$numberLong":"9223372036854775807"},"Name":"Eduardo"}],"truncated":false}""",
            "findOne" => """{"value":{"Name":"Eduardo"}}""",
            _ => """{"value":1532}"""
        };
    }
    public void Dispose() { }
}
