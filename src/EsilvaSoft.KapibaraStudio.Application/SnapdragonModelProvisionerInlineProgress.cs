using System.Globalization;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Application;

internal sealed class SnapdragonModelProvisionerInlineProgress(Action<RemoteModelProgress> report) : IProgress<RemoteModelProgress>
{
    public void Report(RemoteModelProgress value) => report(value);
}
