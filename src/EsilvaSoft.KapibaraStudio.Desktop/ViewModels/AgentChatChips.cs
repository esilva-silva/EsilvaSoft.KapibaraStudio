using System.Collections.ObjectModel;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal sealed class AgentChatChips
{
    internal ObservableCollection<AgentContextChipViewModel> Chips { get; } = [];

    internal void UpsertAutomatic(AgentAttachmentKind kind, bool wanted, string name, string? qualifier)
    {
        var existing = Chips.FirstOrDefault(chip => chip.IsAutomatic && chip.Kind == kind);
        if (!wanted)
        {
            if (existing is not null)
            {
                Chips.Remove(existing);
            }

            return;
        }

        if (existing is null)
        {
            // Automatic chips come first, active file before tab metadata.
            var index = kind == AgentAttachmentKind.ActiveFile ? 0 : Chips.Count(static chip => chip.IsAutomatic);
            Chips.Insert(Math.Min(index, Chips.Count), new AgentContextChipViewModel(kind, name, qualifier, null, isAutomatic: true));
            return;
        }

        existing.Name = name;
        existing.Qualifier = qualifier;
        existing.Error = null;
    }

}
