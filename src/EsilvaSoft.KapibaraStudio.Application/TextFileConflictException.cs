namespace EsilvaSoft.KapibaraStudio.Application;

public sealed class TextFileConflictException(string path, string message) : IOException(message)
{
    public string FilePath { get; } = path;
}
