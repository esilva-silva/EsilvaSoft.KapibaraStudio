using System.Reflection;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.SyntaxHighlighting;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;


internal sealed class AcknowledgingConsoleSession : IConsoleDatabaseSessionFactory, IConsoleDatabaseSession
{
    public IConsoleDatabaseSession Create(IReadOnlyList<ConnectionProfile> resolvedProfiles, int documentLimit, int timeoutMs) => this;

    public Task<string> ExecuteAsync(ConsoleOperation operation, CancellationToken cancellationToken) =>
        Task.FromResult(operation.Method is "find" or "aggregate" ? """{"value":[],"truncated":false}""" : """{"value":{"acknowledged":true},"truncated":false}""");

    public void Dispose() { }
}
