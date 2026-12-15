using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal sealed class WorkspaceProfileEditor(WorkspaceService workspace)
{
    private static string T(string key) => LocalizationViewModel.Current.Resolve(key);


    internal static ConnectionProfile Prepare(ProfileDraft draft, ConnectionProfile? source, Guid? editingId)
    {
        var connectionString = string.IsNullOrWhiteSpace(draft.Username)
            ? draft.ConnectionString
            : AddCredentials(draft.ConnectionString, draft.Username, draft.Password);
        var profile = ConnectionProfile.Create(draft.Name, connectionString, draft.Database, draft.IsReadOnly, draft.IsFavorite, draft.Environment, draft.Color, draft.Tags, draft.Folder)
            with { LocalAiContextEnabled = draft.LocalAiContextEnabled };
        if (source?.SecretReference is not null && string.IsNullOrEmpty(draft.Password) &&
            !string.Equals(connectionString, source.ConnectionString, StringComparison.Ordinal))
            throw new ArgumentException(T("profileCredentialReentryRequired"));
        if (source is not null && source.SecretReference is not null &&
            string.Equals(connectionString, source.ConnectionString, StringComparison.Ordinal) &&
            string.IsNullOrEmpty(draft.Password))
            profile = profile with { SecretReference = source.SecretReference };
        if (editingId is not null)
        {
            profile = profile with { Id = editingId.Value };
        }
        return profile;
    }

    internal async Task<(ConnectionProfile Profile, bool CleanupPending)> SaveAsync(ConnectionProfile profile, CancellationToken cancellationToken)
    {
        await workspace.SaveProfileAsync(profile, cancellationToken);
        var savedProfile = (await workspace.GetProfilesAsync(cancellationToken))
            .Single(saved => saved.Id == profile.Id);
        var cleanupPending = await workspace.HasPendingProfileCredentialCleanupAsync(profile.Id, cancellationToken);
        return (savedProfile, cleanupPending);
    }

    private static string AddCredentials(string connectionString, string username, string password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        ArgumentException.ThrowIfNullOrWhiteSpace(username);
        var schemeEnd = connectionString.IndexOf("://", StringComparison.Ordinal);
        if (schemeEnd < 0)
        {
            throw new ArgumentException(T("invalidMongoUri"), nameof(connectionString));
        }

        var authorityStart = schemeEnd + 3;
        var authorityEnd = connectionString.IndexOfAny(['/', '?'], authorityStart);
        if (authorityEnd < 0)
        {
            authorityEnd = connectionString.Length;
        }

        var authority = connectionString[authorityStart..authorityEnd];
        var host = authority[(authority.LastIndexOf('@') + 1)..];
        return connectionString[..authorityStart] + Uri.EscapeDataString(username.Trim()) + ":" + (string.IsNullOrEmpty(password) ? "${MONGODB_PASSWORD}" : Uri.EscapeDataString(password)) + "@" + host + connectionString[authorityEnd..];
    }
}
