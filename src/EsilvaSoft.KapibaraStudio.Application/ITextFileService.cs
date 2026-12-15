namespace EsilvaSoft.KapibaraStudio.Application;

public interface ITextFileService
{
    Task<TextFileDocument> LoadAsync(string path, CancellationToken cancellationToken = default);

    Task<TextFileRevision> SaveAsync(string path, string content,
        TextFileEncoding encoding = TextFileEncoding.Utf8, bool hasBom = false,
        TextFileRevision? expectedRevision = null, CancellationToken cancellationToken = default);
}
