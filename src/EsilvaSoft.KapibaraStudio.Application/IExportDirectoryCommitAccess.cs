namespace EsilvaSoft.KapibaraStudio.Application;

/// <summary>Optional capability to mark a fully published export package as committed.</summary>
public interface IExportDirectoryCommitAccess
{
    /// <summary>Removes the in-progress marker from an allocated export directory.</summary>
    void MarkExportDirectoryCommitted(string path);
}
