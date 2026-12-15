using EsilvaSoft.KapibaraStudio.Core;
using LiteDB;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;

internal sealed class LiteDbEnvironmentVault
{
    private readonly LiteDbWorkspaceAccess _access;
    private string? _environmentJson;
    private readonly Exception? _environmentReadError;

    internal LiteDbEnvironmentVault(LiteDbWorkspaceAccess access)
    {
        _access = access;
        try { _environmentJson = _access.GetCollection("environmentVault").FindById("current")?["json"].AsString; }
        catch (Exception ex) { _environmentReadError = ex; }
    }

    internal EnvironmentVault LoadEnvironments()
    {
        _access.ThrowIfDisposed();
        if (_environmentReadError is { } error) throw new InvalidDataException("Cofre de ambientes ilegível.", error);
        var json = Volatile.Read(ref _environmentJson);
        if (json is null) return EnvironmentVault.CreateDefault();
        // Return an independent form/snapshot; editing a dialog must not change the active environment.
        var vault = System.Text.Json.JsonSerializer.Deserialize<EnvironmentVault>(json)
            ?? throw new InvalidDataException("Cofre de ambientes ilegível.");
        vault.Validate();
        return vault;
    }

    internal void SaveEnvironments(EnvironmentVault vault)
    {
        vault.Validate();
        var json = System.Text.Json.JsonSerializer.Serialize(vault);
        lock (_access.Gate)
        {
            _ = LoadEnvironments(); // Do not overwrite unreadable/newer data.
            _access.GetCollection("environmentVault").Upsert(new BsonDocument
            {
                ["_id"] = "current", ["json"] = json
            });
            Volatile.Write(ref _environmentJson, json);
        }
    }
}
