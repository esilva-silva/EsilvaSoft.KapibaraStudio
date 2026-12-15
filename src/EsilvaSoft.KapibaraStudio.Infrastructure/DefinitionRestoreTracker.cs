using System.Buffers;
using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using System.Security.Cryptography;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using MongoDB.Bson;
using MongoDB.Bson.IO;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;

internal sealed class DefinitionRestoreTracker
{
    private readonly Dictionary<string, DatabaseDefinitionRestoreItem> _items = new(StringComparer.Ordinal);

    public DefinitionRestoreTracker(DatabaseDefinitionManifest manifest)
    {
        foreach (var collection in manifest.Collections)
        {
            var optionsId = OptionsItemId(collection.Name);
            Add(new DatabaseDefinitionRestoreItem(optionsId, DatabaseDefinitionKind.CollectionOptions, collection.Name, [],
                DatabaseDefinitionCollision.None, DatabaseDefinitionRestoreStatus.Blocked, "NotApplied"));
            if (collection.Validation is not null)
            {
                Add(new DatabaseDefinitionRestoreItem(ValidatorItemId(collection.Name), DatabaseDefinitionKind.Validator, collection.Name,
                    [optionsId], DatabaseDefinitionCollision.None, DatabaseDefinitionRestoreStatus.Blocked, "NotApplied"));
            }

            foreach (var index in collection.Indexes)
            {
                Add(new DatabaseDefinitionRestoreItem(IndexItemId(collection.Name, index.Name), DatabaseDefinitionKind.Index, collection.Name,
                    [optionsId], DatabaseDefinitionCollision.None, DatabaseDefinitionRestoreStatus.Blocked, "NotApplied"));
            }
        }

        var viewNames = manifest.Views.Select(view => view.Name).ToHashSet(StringComparer.Ordinal);
        foreach (var view in manifest.Views)
        {
            var dependencyId = viewNames.Contains(view.ViewOn)
                ? ViewItemId(view.ViewOn)
                : OptionsItemId(view.ViewOn);
            Add(new DatabaseDefinitionRestoreItem(ViewItemId(view.Name), DatabaseDefinitionKind.View, view.Name,
                [dependencyId], DatabaseDefinitionCollision.None, DatabaseDefinitionRestoreStatus.Blocked, "NotApplied"));
        }
    }

    public static string OptionsItemId(string name) => "options:" + Convert.ToHexString(Encoding.UTF8.GetBytes(name));
    public static string ValidatorItemId(string name) => "validator:" + Convert.ToHexString(Encoding.UTF8.GetBytes(name));
    public static string IndexItemId(string collection, string name) => "index:" + Convert.ToHexString(Encoding.UTF8.GetBytes(collection)) + ":" + Convert.ToHexString(Encoding.UTF8.GetBytes(name));
    public static string ViewItemId(string name) => "view:" + Convert.ToHexString(Encoding.UTF8.GetBytes(name));
    public void Mark(string id, DatabaseDefinitionRestoreStatus status, DatabaseDefinitionCollision collision = DatabaseDefinitionCollision.None)
    {
        if (!_items.TryGetValue(id, out var item))
            throw new InvalidOperationException("Item de definição não registrado no relatório interno.");
        _items[id] = item with { Status = status, Collision = collision, ErrorCode = null, SafeMessage = null };
    }

    public void MarkFailed(string id, string code, DatabaseDefinitionCollision collision)
    {
        if (!_items.TryGetValue(id, out var item))
            throw new InvalidOperationException("Item de definição não registrado no relatório interno.");
        _items[id] = item with { Status = DatabaseDefinitionRestoreStatus.Failed, Collision = collision,
            ErrorCode = code, SafeMessage = SafeFailureMessage(code) };
    }

    public void FailAndBlock(string? currentId, string code = "RestoreAborted")
    {
        var failedId = currentId is not null && _items.ContainsKey(currentId)
            ? currentId
            : _items.Values.FirstOrDefault(item => item.ErrorCode == "NotApplied")?.Id;
        foreach (var item in _items.Values.ToArray())
        {
            if (item.Status is DatabaseDefinitionRestoreStatus.Restored or DatabaseDefinitionRestoreStatus.Omitted or DatabaseDefinitionRestoreStatus.Failed)
                continue;
            var isFailure = string.Equals(item.Id, failedId, StringComparison.Ordinal);
            var stableCode = isFailure ? code : "RestoreAborted";
            _items[item.Id] = item with
            {
                Status = isFailure ? DatabaseDefinitionRestoreStatus.Failed : DatabaseDefinitionRestoreStatus.Blocked,
                ErrorCode = stableCode,
                Collision = isFailure && code == "DefinitionConflict" ? DatabaseDefinitionCollision.Conflicting
                    : isFailure && code == "CreateOutcomeUnknown" ? DatabaseDefinitionCollision.Unknown : item.Collision,
                SafeMessage = isFailure ? SafeFailureMessage(code) : "Item não aplicado porque a restauração foi interrompida."
            };
        }
    }

    public DatabaseDefinitionRestoreReport Build() => new DatabaseDefinitionRestoreReport(_items.Values.ToArray()).Validate();

    private void Add(DatabaseDefinitionRestoreItem item) => _items.Add(item.Id, item);

    private static string SafeFailureMessage(string code) => code switch
    {
        "CreateOutcomeUnknown" => "O servidor não confirmou o resultado da criação; verifique o destino antes de repetir.",
        "DefinitionConflict" => "O destino rejeitou a definição por conflito; nenhum comando automático de substituição foi tentado.",
        "DefinitionPreflightRejected" => "Definição não suportada ou inválida; nenhuma escrita foi iniciada.",
        _ => "A operação de restauração falhou; consulte o código estável sem compartilhar dados do servidor."
    };
}
