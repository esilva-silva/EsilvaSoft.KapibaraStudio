using System.Globalization;

namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;

/// <summary>
/// Identidade validada uma única vez por consulta. Construir <see cref="CompletionUsageKey"/> com qualquer
/// componente vazio ou em branco lança, então a validação acontece fora do laço de candidatos. Uma aba sem coleção
/// capturada ou sem forma conhecida fica sem termo de uso e sem chave sintética.
/// </summary>
internal readonly record struct CompletionUsageIdentity(string ConnectionId, string Database, string Collection, string Shape)
{
    public static CompletionUsageIdentity? TryCreate(CompletionContext context)
    {
        if (context.Scope is not { } scope || scope.Connection.ProfileId == Guid.Empty) return null;
        if (string.IsNullOrWhiteSpace(scope.Database) || string.IsNullOrWhiteSpace(scope.Collection)) return null;
        if (string.IsNullOrWhiteSpace(context.ShapeId)) return null;
        // A digital da conexão impede que um perfil editado reaproveite o uso acumulado na configuração anterior.
        var profile = scope.Connection.ProfileId.ToString("N", CultureInfo.InvariantCulture);
        var connectionId = string.IsNullOrWhiteSpace(scope.Connection.Fingerprint)
            ? profile
            : profile + ":" + scope.Connection.Fingerprint;
        return new(connectionId, scope.Database, scope.Collection, context.ShapeId);
    }

    public CompletionUsageKey KeyFor(string symbolId) => new(ConnectionId, Database, Collection, Shape, symbolId);
}
