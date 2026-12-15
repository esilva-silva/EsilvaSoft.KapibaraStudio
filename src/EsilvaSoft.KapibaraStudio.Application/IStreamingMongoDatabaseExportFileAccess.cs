namespace EsilvaSoft.KapibaraStudio.Application;

/// <summary>Optional streaming capability used to import large collection files with bounded memory.</summary>
public interface IStreamingMongoDatabaseExportFileAccess
{
    /// <summary>Opens an existing export file for sequential reading. The caller owns and disposes the stream.</summary>
    Stream OpenRead(string path);
}
