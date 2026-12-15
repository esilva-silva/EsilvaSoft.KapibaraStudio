using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;

internal sealed class ModelDownloadProgress(IProgress<RemoteModelProgress>? progress, long total)
{
    private const long ProgressIntervalMilliseconds = 100;

    private long _lastReport = -1;

    public void Report(long completed, string file, bool force = false)
    {
        if (progress is null) return;
        var now = Environment.TickCount64;
        if (!force && _lastReport >= 0 && now - _lastReport < ProgressIntervalMilliseconds) return;
        _lastReport = now;
        progress.Report(new RemoteModelProgress(completed, total, file));
    }
}
