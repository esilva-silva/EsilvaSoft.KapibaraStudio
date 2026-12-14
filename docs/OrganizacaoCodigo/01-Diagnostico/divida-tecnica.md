# Ordem de intervenção

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-00-008](../tasks/fase-00/OC-00-008-priorizar-divida-por-contexto.md) · [OC-11-006](../tasks/fase-11/OC-11-006-revisar-metricas-e-duplicacoes.md)

A ordem abaixo indica exposição a regressões. A sequência de execução segue o [roteiro](../ROADMAP.md) para que as proteções precedam a extração.

| Candidato | Separação proposta | Risco a caracterizar | Ficha |
| --- | --- | --- | --- |
| [LiteDbConnectionProfileRepository](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure.System/LiteDbConnectionProfileRepository.cs) | Dono do arquivo e repositórios | Perder a última sessão legível | [OC-07-001](../tasks/fase-07/OC-07-001-isolar-banco-local.md) |
| [AgentToolRegistry](../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/AgentToolRegistry.cs) | Registro, política e despacho | Desviar da autorização | [OC-10-001](../tasks/fase-10/OC-10-001-separar-catalogo-de-ferramentas.md) |
| [MongoDatabaseExportImportService](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure/MongoDatabaseExportImportService.cs) | Prévia, execução e retomada | Publicar pacote parcial | [OC-07-004](../tasks/fase-07/OC-07-004-separar-exportacao-de-bancos.md) |
| [MainWindowViewModel](../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/MainWindowViewModel.cs) | Coordenação e ações por fluxo | Redirecionar uma aba | [OC-08-001](../tasks/fase-08/OC-08-001-revisar-composicao-da-janela.md) |
| [AgentChatViewModel](../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/AgentChatViewModel.cs) | Histórico e turno | Eventos fora de ordem | [OC-08-005](../tasks/fase-08/OC-08-005-decompor-painel-do-agente.md) |
| [LocalAiModelService](../../../src/EsilvaSoft.KapibaraStudio.Application/LocalAiModelService.cs) | Catálogo, instalação e runtime | Descarte prematuro | [OC-10-003](../tasks/fase-10/OC-10-003-decompor-gestao-de-modelos.md) |
| [LocalizationViewModel](../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/LocalizationViewModel.cs) | Catálogo, resolvedor e bindings | Perder chaves e notificações | [OC-09-001](../tasks/fase-09/OC-09-001-definir-catalogo-efetivo.md) |

Além do tamanho, observar concentração de interfaces em Application, dependência de estado global e testes acoplados a caminhos físicos. Confirmar duplicação por comportamento antes de consolidar código.

**Referências na revisão inicial** — [MainWindowViewModel](../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/MainWindowViewModel.cs) · [WorkspaceBehaviorTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/WorkspaceBehaviorTests.cs) · [AgentToolRegistry](../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/AgentToolRegistry.cs) · [AgentArchitectureTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentArchitectureTests.cs).
