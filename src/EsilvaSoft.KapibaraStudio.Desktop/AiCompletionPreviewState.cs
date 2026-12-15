namespace EsilvaSoft.KapibaraStudio.Desktop;

/// <summary>Em que ponto está a prévia da IA explícita (<c>Ctrl+;</c>) deste editor.</summary>
public enum AiCompletionPreviewState
{
    /// <summary>Nada pedido, nada à mostra.</summary>
    Idle,

    /// <summary>
    /// Pedido aberto, mas o que está acontecendo é a carga do modelo, não a geração. Estado próprio porque a linha
    /// "carga em andamento" da matriz de fallback pede um indicador distinto — e porque desistir aqui abandona a
    /// espera, e não a carga, que pertence ao serviço de modelo.
    /// </summary>
    Loading,

    /// <summary>Pedido em andamento; o indicador está visível e o texto pode estar crescendo.</summary>
    Generating,

    /// <summary>Candidato final recebido e esperando confirmação explícita do usuário.</summary>
    Preview
}
