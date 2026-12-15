namespace EsilvaSoft.KapibaraStudio.Application;

/// <summary>Optional capability to remove an export directory allocated by the current export operation.</summary>
public interface IExportDirectoryCleanupAccess
{
    /// <summary>Deletes only the specified export directory beneath the adapter's exports root.</summary>
    void DeleteExportDirectory(string path);
}
