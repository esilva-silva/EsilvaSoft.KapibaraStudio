namespace EsilvaSoft.KapibaraStudio.Application;

/// <summary>Raised when a requested text export would replace an existing file.</summary>
public sealed class TextExportFileAlreadyExistsException(string destinationPath, Exception? innerException = null)
    : IOException("O arquivo de destino já existe; escolha outro caminho para não sobrescrever.", innerException)
{
    public string DestinationPath { get; } = destinationPath;
}
