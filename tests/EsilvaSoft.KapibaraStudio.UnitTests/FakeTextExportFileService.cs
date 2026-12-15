using System.Reflection;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.Testing;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class FakeTextExportFileService : ITextExportFileService
{
    public int Calls { get; private set; }
    public string? Path { get; private set; }
    public string? Content { get; private set; }
    public Exception? Failure { get; init; }

    public Task WriteNewAsync(string path, string content, CancellationToken cancellationToken = default)
    {
        Calls++;
        Path = path;
        Content = content;
        return Failure is null ? Task.CompletedTask : Task.FromException(Failure);
    }
}
