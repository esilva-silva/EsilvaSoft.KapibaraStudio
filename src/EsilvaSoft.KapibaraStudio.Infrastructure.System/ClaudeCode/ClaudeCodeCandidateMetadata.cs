namespace EsilvaSoft.KapibaraStudio.SystemAdapters.ClaudeCode;

internal sealed record ClaudeCodeCandidateMetadata(string FinalPath, bool IsDirectory, UnixFileMode Mode,
    Func<byte[]> ReadHeader);
