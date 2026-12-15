namespace EsilvaSoft.KapibaraStudio.Core;

/// <summary>
/// Sanitized result for one independently applied definition. SafeMessage must never contain raw server
/// exceptions, credentials, connection strings, document values or command output.
/// </summary>
public sealed record DatabaseDefinitionRestoreItem(
    string Id,
    DatabaseDefinitionKind Kind,
    string Target,
    IReadOnlyList<string> DependsOn,
    DatabaseDefinitionCollision Collision,
    DatabaseDefinitionRestoreStatus Status,
    string? ErrorCode = null,
    string? SafeMessage = null)
{
    public DatabaseDefinitionRestoreItem Validate()
    {
        if (!IsIdentifier(Id) || string.IsNullOrWhiteSpace(Target) || Target.Contains('\0') ||
            Target.StartsWith("system.", StringComparison.OrdinalIgnoreCase) || Target.Contains('.') || Target.Contains('$'))
        {
            throw new ArgumentException("O item de restauração precisa de identificador e destino válidos, fora de namespaces protegidos.");
        }

        if (!Enum.IsDefined(Kind) || !Enum.IsDefined(Collision) || !Enum.IsDefined(Status))
        {
            throw new ArgumentException("O item de restauração contém um estado não suportado.");
        }

        ArgumentNullException.ThrowIfNull(DependsOn);
        if (DependsOn.Any(dependency => !IsIdentifier(dependency)) || DependsOn.Contains(Id, StringComparer.Ordinal) ||
            DependsOn.Distinct(StringComparer.Ordinal).Count() != DependsOn.Count)
        {
            throw new ArgumentException("As dependências do item são inválidas.", nameof(DependsOn));
        }

        if (Status is DatabaseDefinitionRestoreStatus.Failed or DatabaseDefinitionRestoreStatus.Blocked &&
            string.IsNullOrWhiteSpace(ErrorCode))
        {
            throw new ArgumentException("Itens com falha ou bloqueio precisam de um código de erro estável.", nameof(ErrorCode));
        }

        if (Status is DatabaseDefinitionRestoreStatus.Restored or DatabaseDefinitionRestoreStatus.Omitted &&
            ErrorCode is not null)
        {
            throw new ArgumentException("Itens restaurados ou omitidos não devem carregar código de falha.", nameof(ErrorCode));
        }

        if (SafeMessage is not null && string.IsNullOrWhiteSpace(ErrorCode))
        {
            throw new ArgumentException("Uma mensagem segura precisa estar associada a um código de erro.", nameof(SafeMessage));
        }

        return this;
    }

    private static bool IsIdentifier(string? value) =>
        !string.IsNullOrWhiteSpace(value) && !value.Contains('\0') && !value.Any(char.IsWhiteSpace);
}
