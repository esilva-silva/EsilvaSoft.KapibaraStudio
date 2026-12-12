# Decisões vigentes

Estas decisões definem o plano e os contratos vigentes. Detalhes normativos estão nos contratos de [tools](contratos/tools-agentes.md), [arquivos](contratos/arquivos-agentes.md), [IA local](contratos/ia-local.md), na [arquitetura](03-arquitetura-e-invariantes.md) e em [distribuição](07-distribuicao-e-suporte.md); resultados e limitações na [baseline](09-baseline-de-validacao.md).

| ID | Decisão | Consequência verificável |
| --- | --- | --- |
| MVP-D01 | Studio desktop para gestão cotidiana e desenvolvimento MongoDB. | Manter EsilvaSoft.KapibaraStudio, .NET 10/Avalonia, Windows/Linux, MIT e pt-BR. |
| MVP-D02 | `docs` é a única árvore oficial, autossuficiente. | Consolidar contratos e evidências necessários; não depender de links ao acervo removido ou a revisões antigas. |
| MVP-D03 | Seis fases, v0.10.0 até v0.15.0, são alvos documentais, conforme plano aprovado em 06/11/2026. | v1.0.0 fica fora deste plano. Nenhuma mudança automática em binário, tags, pacotes ou identidade de releases antigas. |
| MVP-D04 | IA local precede conclusão Copilot. | Fase 1 delimita limpeza/base; Fase 2 fecha IA local (autocomplete em CPU, agente em GPU conforme MVP-D17); Fase 3 fecha Copilot residual. |
| MVP-D05 | O catálogo vigente define MVP-001..015. | Requisitos implementados são reaproveitados, sem reimplementação por mudança de plano. |
| MVP-D06 | Cortes do tópico 2 executados pela Task-R 1, com validação por lote. | Inventariar dependências e compatibilidade antes de remover; Console/aggregate e proteções permanecem. |
| MVP-D07 | Providers externos são preservados e adiados em Melhorias. | Não eliminar composição/contratos necessários nem criar autenticação paralela; Claude Code oficial preservado. |
| MVP-D08 | IA é opcional e autocomplete IA é explícito. | Ctrl+Espaço determinístico; Ctrl+; chama IA; ausência de modelo não bloqueia uso cotidiano. |
| MVP-D09 | Tools não consultam documentos nem escrevem MongoDB. | Apenas metadados/índices e saídas humanas capturadas; consentimento não amplia essa fronteira. |
| MVP-D10 | Evidência é específica por camada/ambiente. | Implementação e validação separadas; nenhuma homologação real inferida de Headless ou snapshots históricos. |
| MVP-D11 | Atualização respeita instalação Linux gerenciada. | Gerenciador atualiza pacote; aplicativo não sobrescreve arquivos gerenciados; dados do usuário preservados. |
| MVP-D12 | KapiLab apoia avaliação, sem virar gate de toda pesquisa. | Hardware real (CPU no autocomplete, GPU no agente) e qualidade do Studio são gates; treino/publicação de pesos são externos. |
| MVP-D13 | Recuperação dos modos retirados conserva texto e origem. | Campo aditivo `LegacyMode` na sessão v2; abrir como Texto, sem converter/executar. Adaptação ao Console é explícita. Entrada JSON antiga permanece acessível com opt-in. Evidência na Task-R 1/L2. |
| MVP-D14 | O agente local aceita famílias de modelo declaradas pelo pacote (07/12/2026, KS-US11). | `AgentPromptFamilies` lista Qwen3, DeepSeek-R1 sobre Qwen3 e Qwen3.5 com o mesmo protocolo de tools e de raciocínio; família ou contrato desconhecido não vira agente; pacotes Qwen3 não mudam. |
| MVP-D15 | Diálogos de escolha têm teclado previsível, sem confirmar ação destrutiva por atalho (11/12/2026). | Esc sempre cancela. Diálogos comuns: Enter aciona a primeira escolha e letras sublinhadas selecionam cada botão. Diálogos destrutivos (`Dialogs.ConfirmDestructiveAsync`) não têm Enter nem letras; o foco fica em Cancelar. |
| MVP-D16 | O construtor UUID C# legacy chama-se `CSUUID` (11/12/2026). | Exibição, Preferências, autocomplete, scripts gerados e Console usam `CSUUID("…")` (Binary subtype 3, mesma ordem de bytes). O nome anterior `CGUUID` continua aceito só na entrada para preservar rascunhos e histórico; nunca é gerado. |
| MVP-D17 | Na Fase 2, o agente local não tem suporte a CPU (11/12/2026). | O agente usa pacote de GPU (DirectML no Windows); o pacote publicado agent-v2 `dml-fp16` é a referência do papel. Não se espera pacote de agente para CPU nesta fase, e com CPU escolhida explicitamente o carregamento falha com o motivo, sem trocar de hardware em silêncio. O autocomplete continua em CPU (Nano/Small v4). Sem GPU compatível, o agente fica indisponível e o restante do Studio continua utilizável. |
| MVP-D18 | O agente local em DirectML tem perfis Nano, Lite, Standard e Standard INT4 experimental, escolhidos pelo orçamento real da GPU (11/12/2026). | Cada perfil fixa repositório, pasta, revisão, margem e limites ([contrato](contratos/ia-local.md#perfis-directml-do-agente-mvp-d18)), e o bloco `profile` do pacote vence esses valores; perfil sem revisão fixada não é listado nem escolhido. O orçamento vem do DXGI do adaptador do WinML casado por LUID; sem DirectML o agente fica indisponível, sem CPU. Antes de carregar escolhe-se o maior perfil que cabe; falhas reduzem o contexto, depois o perfil, depois desligam o agente com mensagem. Um modelo residente por vez, inferência serializada, descarga do agente após 5 min ociosos (configurável) e sob pressão de memória sem geração ativa; autocomplete e agente nunca ficam juntos na GPU. Trabalhador fora de processo fica como próximo passo, fora desta entrega. |

## Parâmetros ainda a fixar durante as entregas

Pacote de referência por papel (autocomplete CPU, agente GPU), equipamento, corpus e limites de qualidade/latência/memória; matriz mínima de Windows/Linux, MongoDB, autenticações e formatos de instalação; versões oficiais Copilot compatíveis e responsáveis pelo aceite de termos. Registrar os valores e justificativas antes dos ensaios correspondentes, sem inventar números para declarar sucesso.

Mudança de comportamento exige atualizar requisito, arquitetura/design system/guia afetados, decisão e evidência. Remoção de superfície exige tratar sessões/rascunhos antigos e preservar recuperação.
