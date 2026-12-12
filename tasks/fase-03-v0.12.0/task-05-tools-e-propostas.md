# F03-T05 — Completar tools, permissões, propostas e arquivos

**Estado de execução:** aceita na validação da Fase 03 declarada pelo responsável em 16/11/2026. **Versão-alvo:** v0.12.0.

**Requisitos relacionados:** MVP-011, MVP-014. **Entregas oficiais:** F03-E04, F03-E05.

[Índice da fase](README.md) · [Critérios da fase oficial](../../docs/MVP/fases/fase-03-v0.12.0.md)

## Objetivo e dependências

Completar tools, permissões, propostas e arquivos, completando as lacunas descritas abaixo e reaproveitando implementação e aceites existentes. Não incluir funcionalidades de Melhorias, novos providers ou retomada de superfícies retiradas.

**Depende de:** [F03-T02](../fase-03-v0.12.0/task-02-conta-e-runtime.md), [F03-T03](../fase-03-v0.12.0/task-03-conversas-e-streaming.md), [F03-T04](../fase-03-v0.12.0/task-04-sessoes-e-recuperacao.md).

**Gate da fase:** IA local da fase 02 aceita nos critérios aplicáveis; reutilizar registry, sessões, permissões e adapters.

## Referências obrigatórias

- [Regras do repositório](../../AGENTS.md)
- [Regras comuns e comandos](../README.md#regras-comuns-de-validação)
- [Catálogo e estado](../../docs/MVP/02-requisitos-e-estado.md)
- [Arquitetura e invariantes](../../docs/MVP/03-arquitetura-e-invariantes.md)
- [Design system](../../docs/MVP/04-design-system.md)
- [Validação e evidências](../../docs/MVP/06-validacao-e-evidencias.md)
- [Baseline histórica](../../docs/MVP/09-baseline-de-validacao.md)
- [Tools de agentes](../../docs/MVP/contratos/tools-agentes.md)
- [Criação de arquivos](../../docs/MVP/contratos/arquivos-agentes.md)
- [Distribuição e suporte](../../docs/MVP/07-distribuicao-e-suporte.md)

## Execução

- [x] Para cada tool vigente, registrar sucesso, checkbox desmarcado, consentimento ausente, grant insuficiente, revogação durante await/auditoria, confirmação negada/expirada, falha de ponte/auditoria, limites, cancelamento e eventos tardios.
- [x] Marcar N/A somente com justificativa para cenário realmente inaplicável; confirmar roundtrip oficial e serviços reais quando exigidos, incluindo Atlas sem usar falha como prova de sucesso.
- [x] Validar revisão, conflito e Undo das propostas no buffer; criação com opt-in, confirmação exata, contenção/links nativos, concorrência e não sobrescrita.
- [x] Demonstrar recuperação quando falha ocorrer após possível efeito; usar apenas saídas humanas capturadas para documentos, nunca query/write MongoDB por tools.
- [x] Corrigir defeitos comprovados no escopo, validar o impacto e atualizar os documentos oficiais afetados; não encerrar somente com outro plano quando houver implementação necessária.
- [x] Registrar evidências e limitações pelo procedimento oficial, sem transportar contagens antigas como resultado do checkout.

## Aceite e validação

Matriz por cenário/tool está completa com evidência individual ou bloqueio explícito; aprovação nunca amplia a fronteira das tools.

- **Automatizável:** executar testes relevantes de comportamento/falha quando houver alteração de código e os checks das regras comuns. Para trabalho somente documental, verificar links e diff; não alegar testes do produto.
- **Real/nativo:** executar os cenários reais especificados nesta tarefa com ambiente identificado; separar MongoDB/modelo/runtime oficial de mocks e desktop nativo de Headless. Quando a tarefa apenas prepara uma matriz ou reconcilia evidências, não apresentar essa preparação como homologação.
- **Conclusão:** todos os critérios obrigatórios desta tarefa devem estar aprovados e vinculados às entregas oficiais. Critério inaplicável exige justificativa; falho, ignorado ou não exercitado permanece aberto.

## Registro de execução

`CopilotRegistryRoundtripTests` verifica o registry real com adaptador stdio controlado e correlação das respostas. `CopilotProductToolRuntimeTests`, `CopilotConfirmationAuditBoundaryTests` e `AgentPermissionEvaluatorTests` exercitam permissões, limites e auditoria. `AgentEditProposalEditorUndoTests`, `AgentEditProposalMutationConcurrencyTests` e `AgentWorkspaceFileCreationIntegrationTests` exercitam revisão, conflito, Undo e criação protegida em arquivos locais.

Rodada de 16/11/2026 no Windows x64, snapshot `441d3e3` com alterações locais da fase. Comandos e totais no [registro da rodada](../../docs/MVP/fases/fase-03-v0.12.0.md#rodada-de-implementação).

### Validação manual do responsável

O [aceite de 16/11/2026](../../docs/MVP/fases/fase-03-v0.12.0.md#rodada-de-implementação) abrange a fase. Os passos abaixo compõem o roteiro de reprodução. Os registros técnicos mantêm os resultados observados nas rodadas documentadas.

Use o catálogo de 11 tools no [contrato](../../docs/MVP/contratos/tools-agentes.md). Registre por tool sucesso, desmarcada, consentimento/grant ausente, revogação durante operação ou auditoria, confirmação negada/expirada quando aplicável, falha de ponte/auditoria, limites, cancelamento e evento tardio. Use MongoDB descartável para metadados e Atlas para sucesso de `get_search_indexes`. Para resultados e diagnósticos, execute a consulta manualmente e confira que a tool só usa a captura em memória. Em pasta descartável, revise, aplique e desfaça uma proposta e provoque conflito no buffer. Para arquivo novo, teste opt-in, destino exato, links, corrida, arquivo existente e falha após possível efeito. `CopilotProductToolManualTests` oferece sondas explícitas de contexto, metadados e proposta.

Registrar ambiente, versões, esperado e observado, resultado por cenário e evidência sanitizada.
