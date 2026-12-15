using System.Collections.ObjectModel;
using System.Globalization;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal sealed class WorkspaceTabResults
{
    private readonly Dictionary<StructuredResultSet, IReadOnlyList<ResultDocumentViewModel>> _documentViews = [];
    private readonly Dictionary<ConsoleResultSet, StructuredResultSet> _consoleSets = new(ReferenceEqualityComparer.Instance);
    private ResultTreeState _treeState = new();

    internal ObservableCollection<ResultDocumentViewModel> ResultDocuments { get; } = [];
    internal ObservableCollection<ResultNodeViewModel> ResultTree { get; } = [];
    internal StructuredResultSet[] Sets { get; private set; } = [];
    internal ResultDocumentViewModel? PendingSelection { get; set; }
    internal bool IsSynchronizingSelection { get; set; }
    internal IReadOnlyList<string> Documents { get; set; } = [];
    internal UuidDisplayPolicy Policy { get; set; } = UuidDisplayPolicy.Default;
    internal Guid? ProfileId { get; set; }
    internal Guid? SourceGenerationId { get; set; }
    internal bool IsConsole { get; set; }
    internal bool IsRenderable { get; set; }
    internal string? EmptyKey { get; set; }
    internal string Metrics { get; set; } = "";

    internal void ReplaceSets(StructuredResultSet[] sets, IReadOnlyList<ConsoleResultSet>? console)
    {
        Sets = sets;
        _consoleSets.Clear();
        if (console is not null)
        {
            for (var index = 0; index < console.Count; index++)
                _consoleSets[console[index]] = sets[index];
        }
    }

    internal void Reset()
    {
        Sets = [];
        _consoleSets.Clear();
        _documentViews.Clear();
        _treeState = new();
    }

    internal IReadOnlyList<ResultDocumentViewModel> ViewsFor(StructuredResultSet? set) =>
        set is not null && _documentViews.TryGetValue(set, out var views) ? views : [];

    internal ConsoleResultSet? ConsoleFor(StructuredResultSet set) =>
        _consoleSets.FirstOrDefault(pair => ReferenceEquals(pair.Value, set)).Key;

    internal StructuredResultSet? FindSet(ConsoleResultSet? console) =>
        console is not null ? _consoleSets.GetValueOrDefault(console) : null;

    internal StructuredResultSet GetSet(ConsoleResultSet console) => _consoleSets[console];

    internal ResultDocumentViewModel? SelectVisibleDocument(
        IReadOnlyList<ResultDocumentViewModel> views, ResultDocumentViewModel? current)
    {
        var preferred = PendingSelection is { } pending && views.Contains(pending) ? pending
            : current is not null && views.Contains(current) ? current : views.Count > 0 ? views[0] : null;
        if (ResultDocuments.SequenceEqual(views)) return preferred;

        var previous = IsSynchronizingSelection;
        IsSynchronizingSelection = true;
        try
        {
            ResultDocuments.Clear();
            foreach (var view in views)
                ResultDocuments.Add(view);
        }
        finally { IsSynchronizingSelection = previous; }
        return preferred;
    }

    internal ResultNodeViewModel? FindDocumentNode(ResultDocumentViewModel document)
    {
        if (_treeState.DocumentNodes.TryGetValue(document, out var node)) return node;
        var key = "s" + document.Document.Set.Number.ToString(CultureInfo.InvariantCulture);
        if (ResultTree.FirstOrDefault(item => item.Kind == ResultNodeKind.ResultSet && item.Key == key) is not { } set)
            return null;
        set.IsExpanded = true;
        return _treeState.DocumentNodes.GetValueOrDefault(document);
    }

    internal void ApplyViews(ResultPresentation presentation)
    {
        _documentViews.Clear();
        foreach (var pair in presentation.Views)
            _documentViews.Add(pair.Key, pair.Value);
    }

    internal ResultDocumentViewModel? FindDocument(int setNumber, int position) =>
        _documentViews.FirstOrDefault(pair => pair.Key.Number == setNumber).Value?.ElementAtOrDefault(position);

    internal void PopulateTree()
    {
        _treeState.DocumentNodes.Clear();
        foreach (var set in Sets)
        {
            var representation = Policy.ResolveOptions(set.Origin.ProfileId ?? ProfileId);
            var views = _documentViews.GetValueOrDefault(set);
            if (IsConsole)
                ResultTree.Add(ResultNodeViewModel.ForSet(set, views, representation, _treeState));
            else
                foreach (var node in ResultNodeViewModel.SetContent(set, views ?? [], representation, _treeState))
                    ResultTree.Add(node);
        }

        if (_treeState.Rendered) return;
        _treeState.Rendered = true;
        // A new result opens the first set with documents, and its document when it is the only one.
        var first = IsConsole ? ResultTree.FirstOrDefault(node => node.DocumentCount > 0) : null;
        if (first is not null) first.IsExpanded = true;
        var documents = (IsConsole ? first?.Children ?? [] : ResultTree).Where(node => node.IsDocument).ToArray();
        if (documents.Length == 1) documents[0].IsExpanded = true;
    }
}
