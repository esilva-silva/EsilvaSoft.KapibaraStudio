
namespace EsilvaSoft.KapibaraStudio.IntegrationTests;
internal sealed record LiteDbTeardownDiagnosticsSnapshot(DateTimeOffset CapturedAtUtc, string TestCase, string DirectoryPath,
    string? FilePath, int HResult, int ObserverProcessId, string Status, uint? NativeError,
    IReadOnlyList<LiteDbTeardownDiagnosticsProcessIdentity> ResourceUsers);
