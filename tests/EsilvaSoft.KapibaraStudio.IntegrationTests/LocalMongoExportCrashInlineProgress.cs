namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed class LocalMongoExportCrashInlineProgress<T>(Action<T> report) : IProgress<T>
{
    public void Report(T value) => report(value);
}
