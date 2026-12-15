namespace EsilvaSoft.KapibaraStudio.Infrastructure;

internal static class LiteDbCredentialJournal
{
    internal const int CredentialJournalSchemaVersion = 1;

    /// <summary>
    /// A journal written by a newer version is never interpreted or rewritten: recovery stops visibly and the
    /// record stays intact for that version.
    /// </summary>
    internal static void EnsureKnownCredentialJournal(int schemaVersion)
    {
        if (schemaVersion != CredentialJournalSchemaVersion)
            throw new InvalidDataException("Registro de recuperação de credenciais com versão desconhecida; nada foi alterado.");
    }
}
