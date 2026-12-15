using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

public sealed partial class AgentChatMessageItem : AgentChatItemViewModel
{
    public AgentChatMessageItem(AgentChatRole role, string text, AgentMessageId? messageId = null,
        IReadOnlyList<AgentAttachmentDescriptor>? attachments = null)
    {
        Role = role;
        MessageId = messageId;
        _content = text;
        _isStreaming = role == AgentChatRole.Agent && messageId is not null;
        Attachments = attachments ?? [];
        UpdateBlocks(text);
    }

    public AgentChatRole Role { get; }

    public AgentMessageId? MessageId { get; }

    public bool IsUser => Role == AgentChatRole.User;

    public string RoleLabel => Text.Resolve(IsUser ? "agentRoleUser" : "agentRoleAgent");

    /// <summary>Descriptors of the chips sent with this message (name, kind, size — never the content).</summary>
    public IReadOnlyList<AgentAttachmentDescriptor> Attachments { get; }

    public bool HasAttachments => Attachments.Count > 0;

    /// <summary>Memory-only measurement of the authorized request used by this originating message.</summary>
    public AgentContextMeasurement? ContextMeasurement { get; init; }
    public bool HasContextMetrics => ContextMeasurement is not null;
    public string ContextMetricsDetails => AgentMetricText.Context(ContextMeasurement, sent: true);

    /// <summary>"Anexos: clientes.json (1,2 KB) · developercluster › CakeShop" — identity only.</summary>
    public string AttachmentsText => HasAttachments
        ? Text.Format("agentMessageAttachments", string.Join(" · ", Attachments.Select(AgentContextChipViewModel.DescribeDescriptor)))
        : "";

    /// <summary>Model text is displayed as data only; it never triggers commands, approvals or queries.</summary>
    [ObservableProperty] private string _content;

    [ObservableProperty] private bool _isStreaming;

    public string StreamingLabel { get; } = Text.Resolve("agentStreaming");

    public ObservableCollection<AgentChatMessageBlock> Blocks { get; } = [];

    partial void OnContentChanged(string value) => UpdateBlocks(value);

    private void UpdateBlocks(string content)
    {
        var parsed = AgentChatMessageBlock.Parse(content);
        for (var index = 0; index < parsed.Count; index++)
        {
            var block = parsed[index];
            if (index < Blocks.Count && Blocks[index].IsCode == block.IsCode)
            {
                // Preserve each block/control identity during streaming (selection, scroll and focus).
                Blocks[index].Text = block.Text;
                Blocks[index].Language = block.Language;
            }
            else if (index < Blocks.Count) Blocks[index] = block;
            else Blocks.Add(block);
        }
        while (Blocks.Count > parsed.Count) Blocks.RemoveAt(Blocks.Count - 1);
    }

    internal void Append(string fragment) => Content += fragment;
}
