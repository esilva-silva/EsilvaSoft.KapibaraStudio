namespace EsilvaSoft.KapibaraStudio.Application;

/// <summary>Writes serialized text to a new file, creating its parent directory and never replacing an existing file.</summary>
public interface ITextExportFileService
{
    Task WriteNewAsync(string path, string content, CancellationToken cancellationToken = default);
}
