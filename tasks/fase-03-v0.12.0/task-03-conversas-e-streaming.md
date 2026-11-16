# F03-T03 — Validar conversas e streaming

**Estado de execução:** aceita na validação da Fase 03 declarada pelo responsável em 16/11/2026. **Versão-alvo:** v0.12.0.

**Requisitos relacionados:** MVP-011, MVP-014. **Entregas oficiais:** F03-E03.

[Índice da fase](README.md) · [Critérios da fase oficial](../../docs/MVP/fases/fase-03-v0.12.0.md)

## Objetivo e dependências

Validar conversas e streaming, completando as lacunas descritas abaixo e reaproveitando implementação e aceites existentes. Não incluir funcionalidades de Melhorias, novos providers ou retomada de superfícies retiradas.

**Depende de:** [F03-T02](../fase-03-v0.12.0/task-02-conta-e-runtime.md).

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

- [ ] Exercitar streaming, falha e morte do processo: encerrar turno sem replay e rejeitar evento tardio.
- [ ] Operar duas conversas com snapshots de origem distintos; trocar Explorer/aba durante await e cancelar somente a origem solicitada.
- [ ] Validar create/resume, restart/retomada e revalidação de permissões antes do envio de contexto.
- [ ] Cobrir caminhos determinísticos com testes controlados e confirmar roundtrip no runtime oficial.
- [ ] Corrigir defeitos comprovados no escopo, validar o impacto e atualizar os documentos oficiais afetados; não encerrar somente com outro plano quando houver implementação necessária.
- [ ] Registrar evidências e limitações pelo procedimento oficial, sem transportar contagens antigas como resultado do checkout.

## Aceite e validação

Conversas isolam contexto/destino/cancelamento e falhas não duplicam envio nem reabrem turnos concluídos.

- **Automatizável:** executar testes relevantes de comportamento/falha quando houver alteração de código e os checks das regras comuns. Para trabalho somente documental, verificar links e diff; não alegar testes do produto.
- **Real/nativo:** executar os cenários reais especificados nesta tarefa com ambiente identificado; separar MongoDB/modelo/runtime oficial de mocks e desktop nativo de Headless. Quando a tarefa apenas prepara uma matriz ou reconcilia evidências, não apresentar essa preparação como homologação.
- **Conclusão:** todos os critérios obrigatórios desta tarefa devem estar aprovados e vinculados às entregas oficiais. Critério inaplicável exige justificativa; falho, ignorado ou não exercitado permanece aberto.

## Registro de execução

`CopilotFakeStdioRuntimeTests` exercita create/resume, duas conversas ativas, cancelamento isolado e restrições reaplicadas antes do envio em stdio controlado. `CopilotSessionErrorTests` cobre falha de runtime, `CopilotEventReplayTests` cobre replay e eventos tardios, e `AgentChatTurnSnapshotTests` cobre mudanças de aba, arquivo e permissões enquanto operações estão em espera.

Rodada de 16/11/2026 no Windows x64, snapshot `441d3e3` com alterações locais da fase. Comandos e totais no [registro da rodada](../../docs/MVP/fases/fase-03-v0.12.0.md#rodada-de-implementação).

### Validação manual do responsável

O [aceite de 16/11/2026](../../docs/MVP/fases/fase-03-v0.12.0.md#rodada-de-implementação) abrange a fase. Os passos abaixo compõem o roteiro de reprodução. Os registros técnicos mantêm os resultados observados nas rodadas documentadas.

Abra duas conversas Copilot com abas sintéticas distintas. Envie nas duas, troque de aba durante o streaming e cancele só uma. Confira origem e destino dos deltas, ausência de replay e preservação da outra conversa. Encerre o runtime durante uma resposta e confirme erro terminal sem reenvio automático. Reabra uma sessão com permissões alteradas e confirme a revalidação antes de enviar contexto. Sondas explícitas disponíveis em `CopilotOfficialRuntimeManualTests`, incluindo `OfficialRuntimeCreatesStreamsAndDeletesVolatileSession` e `OfficialAdapterCancelsLiveTurnAndReportsPossibleEffect`.

Registrar ambiente, versões, esperado e observado, resultado por cenário e evidência sanitizada.
