using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

[SuppressMessage("Performance", "CA1852:Seal internal types", Justification = "DispatchProxy creates a derived type at runtime.")]
internal class AgentMongoSourceSentinel : DispatchProxy
{
    internal const string DatabaseName = "synthetic_metadata_only";
    private ConcurrentQueue<string> _calls = null!;

    internal static T Observe<T>(ConcurrentQueue<string> calls) where T : class
    {
        var source = Create<T, AgentMongoSourceSentinel>();
        ((AgentMongoSourceSentinel)(object)source)._calls = calls;
        return source;
    }

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        var method = targetMethod?.Name ?? "unknown";
        // Registrar antes de falhar, pois o registro de ferramentas pode converter exceções em recusa.
        _calls.Enqueue(method);
        if (targetMethod?.DeclaringType == typeof(IMongoMetadataSource) &&
            method == nameof(IMongoMetadataSource.ListDatabaseNamesBoundedAsync))
            return Task.FromResult(new BoundedMetadataResult<string>([DatabaseName], false));
        throw new AssertionException($"Adaptador inesperado na autorização de ferramentas: {method}.");
    }
}
