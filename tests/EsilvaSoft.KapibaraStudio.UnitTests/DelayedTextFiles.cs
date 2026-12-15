using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.Testing;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class DelayedTextFiles : ITextFileService
{
    public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public string? CapturedText { get; private set; }
    public Task<TextFileDocument> LoadAsync(string path, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public async Task<TextFileRevision> SaveAsync(string path, string content, TextFileEncoding encoding = TextFileEncoding.Utf8,
        bool hasBom = false, TextFileRevision? expectedRevision = null, CancellationToken cancellationToken = default)
    {
        CapturedText = content; Started.SetResult();
        await Release.Task.WaitAsync(cancellationToken);
        return new TextFileRevision(content.Length, DateTime.UtcNow, new string('A', 64));
    }
}
