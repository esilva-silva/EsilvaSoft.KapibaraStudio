using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;


/// <summary>Enumerates DXGI adapters; replaced by a fake in tests, so the matching never needs a GPU.</summary>
public interface IDxgiAdapterSource
{
    /// <exception cref="InvalidOperationException">DXGI could not be created or queried.</exception>
    IReadOnlyList<DxgiAdapterInfo> EnumerateAdapters();
}
