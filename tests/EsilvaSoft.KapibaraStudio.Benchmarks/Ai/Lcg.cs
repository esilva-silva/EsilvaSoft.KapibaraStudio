using System.Globalization;
using System.Text;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Context;

namespace EsilvaSoft.KapibaraStudio.Benchmarks.Ai;

/// <summary>
/// Gerador congruencial linear de 32 bits (constantes de Numerical Recipes). Existe para que a variação textual do
/// dataset seja reproduzível caso a caso e independente da ordem de geração — <see cref="Random"/> não oferece essa
/// garantia entre versões de runtime.
/// </summary>
internal struct Lcg(int seed)
{
    private uint _state = unchecked((uint)seed);

    public int Next(int exclusiveBound)
    {
        _state = unchecked((_state * 1664525u) + 1013904223u);
        return exclusiveBound <= 0 ? 0 : (int)((_state >> 8) & 0x7FFFFF) % exclusiveBound;
    }
}
