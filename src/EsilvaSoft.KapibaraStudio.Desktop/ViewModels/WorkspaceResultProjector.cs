using System.Text;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal static class WorkspaceResultProjector
{
    internal static ResultPresentation Prepare(StructuredResultSet[] sets, UuidDisplayPolicy policy, Guid? profileId, bool isConsole, CancellationToken token)
    {
        var documentViews = new Dictionary<StructuredResultSet, IReadOnlyList<ResultDocumentViewModel>>();
        var primary = policy.Resolve(profileId);
        var unknown = 0;
        var text = new StringBuilder();
        var segments = new List<ResultTextSegment>();
        foreach (var set in sets)
        {
            var representation = policy.ResolveOptions(set.Origin.ProfileId ?? profileId);
            if (text.Length > 0) text.Append("\n\n");
            if (isConsole) text.Append("// ").Append(SetHeader(set, representation.Uuid == primary ? null : representation.Uuid)).Append('\n');
            if (set.Documents is { } documents)
            {
                var views = documents.Select(document => { token.ThrowIfCancellationRequested(); return new ResultDocumentViewModel(document, representation); }).ToArray();
                documentViews[set] = views;
                if (views.Length == 0 && isConsole) text.Append("// ").Append(LocalizationViewModel.Current.Resolve("noDocumentInResult"));
                for (var i = 0; i < views.Length; i++)
                {
                    var view = views[i];
                    if (i > 0) text.Append("\n\n");
                    if (!view.Document.IsValid) text.Append("// ").Append(view.Label).Append(": JSON inválido — ").Append(view.Document.InvalidJsonMessage).Append('\n');
                    unknown += view.UnknownLegacyUuidCount;
                    segments.Add(new(text.Length, view.FormattedJson.Length, view));
                    text.Append(view.FormattedJson);
                }
            }
            else
            {
                var display = IdentifierRepresentationService.FormatForDisplay(ExtendedJsonFormatter.TryFormat(set.Json, out var formatted, out _) ? formatted : set.Json, representation);
                unknown += display.UnknownLegacyCount;
                text.Append(display.Text);
            }
        }
        token.ThrowIfCancellationRequested();
        return new(documentViews, segments, text.ToString(), unknown, primary);
    }


    private static string SetHeader(StructuredResultSet set, UuidRepresentation? distinctRepresentation) =>
        set.Label + (set.Method is null ? "" : " · " + set.Method)
        + (set.Documents is { } documents ? " · " + LocalizationViewModel.Current.Format("documentCountSuffix", documents.Count) : "")
        + (set.IsTruncated ? LocalizationViewModel.Current.Resolve("truncatedSuffix") : "")
        + (set.Completeness == ResultCompleteness.PartialProjection ? LocalizationViewModel.Current.Resolve("partialProjectionSuffix") : "")
        + (distinctRepresentation is { } representation ? " · UUID " + UuidCodec.DisplayName(representation) : "");

}
