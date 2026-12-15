using System.Runtime.CompilerServices;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.LocalAi.Core;

/// <summary>
/// Se um pedido de geração pode carregar (ou trocar) o modelo. Avaliações do laboratório podem exigir
/// <see cref="LoadedOnly"/> para não alterar o modelo carregado. Digitação não pede geração nem carga;
/// IA explícita e agente podem carregar sob demanda.
/// </summary>
public enum AiModelLoadPolicy : byte
{
    /// <summary>Carrega o modelo desta chave sob demanda, descarregando o anterior quando a chave difere.</summary>
    LoadIfNeeded,
    /// <summary>Só atende se o modelo desta exata chave já estiver carregado; caso contrário recusa sem efeito algum.</summary>
    LoadedOnly
}
