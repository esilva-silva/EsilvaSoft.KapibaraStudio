namespace EsilvaSoft.KapibaraStudio.Application.AiContext;

/// <summary>
/// Remove primeiro os fatos menos relevantes, depois reduz geometricamente a janela do editor.
/// Preserva o cabeçalho que define o formato da entrada do modelo.
/// </summary>
internal sealed class AiContextCutState(int facts, int prefixCharacters, int suffixCharacters)
{
    public int KeptFacts { get; private set; } = facts;
    public int PrefixCharacters { get; private set; } = prefixCharacters;
    public int SuffixCharacters { get; private set; } = suffixCharacters;

    public bool TryCut()
    {
        if (KeptFacts > 0) { KeptFacts--; return true; }
        if (PrefixCharacters == 0 && SuffixCharacters == 0) return false;
        PrefixCharacters = Shrink(PrefixCharacters);
        SuffixCharacters = Shrink(SuffixCharacters);
        return true;
    }

    private static int Shrink(int characters)
    {
        if (characters <= 0) return 0;
        var next = (int)(characters * AiContextPipeline.WindowShrinkFactor);
        return next >= characters ? characters - 1 : next;
    }
}
