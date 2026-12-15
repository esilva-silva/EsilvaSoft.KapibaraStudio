namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;

internal sealed record StringTextSnapshotHistory(long Sequence, TextChange? Change, StringTextSnapshotHistory? Previous);
