namespace EsilvaSoft.KapibaraStudio.Application;

public sealed record TextFileDocument(
    string Path,
    string Content,
    TextFileEncoding Encoding,
    bool HasBom,
    TextFileRevision Revision);
