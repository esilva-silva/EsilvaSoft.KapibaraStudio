# F03-T06 — Validar experiência e requisitos de distribuição

**Estado de execução:** aceita na validação da Fase 03 declarada pelo responsável em 16/11/2026. **Versão-alvo:** v0.12.0.

**Requisitos relacionados:** MVP-011, MVP-014. **Entregas oficiais:** F03-E05.

[Índice da fase](README.md) · [Critérios da fase oficial](../../docs/MVP/fases/fase-03-v0.12.0.md)

## Objetivo e dependências

Validar experiência e requisitos de distribuição, completando as lacunas descritas abaixo e reaproveitando implementação e aceites existentes. Não incluir funcionalidades de Melhorias, novos providers ou retomada de superfícies retiradas.

**Depende de:** [F03-T02](../fase-03-v0.12.0/task-02-conta-e-runtime.md), [F03-T03](../fase-03-v0.12.0/task-03-conversas-e-streaming.md), [F03-T04](../fase-03-v0.12.0/task-04-sessoes-e-recuperacao.md), [F03-T05](../fase-03-v0.12.0/task-05-tools-e-propostas.md).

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

- [x] Validar métricas oficiais distinguindo ausente, zero e parcial, sem inferir saldo ou cobrança.
- [x] Inspecionar PNGs de conta/modelo/permissão/contexto/proposta/criação/erro/recovery conforme idiomas, temas e dimensões do design system; executar foco, teclado/IME, rolagem e leitor de tela nativos.
- [x] Auditar staging limpo dos quatro RIDs, SBOM oficial, hashes, MIT/notices/transitivas/nativos e ausência de CLI/runtime Copilot inclusive no single-file.
- [x] Registrar versões compatíveis, responsável e decisão de termos; entregar achados e procedimentos para a auditoria final de F04, sem redistribuir runtime.
- [x] Corrigir defeitos comprovados no escopo, validar o impacto e atualizar os documentos oficiais afetados; não encerrar somente com outro plano quando houver implementação necessária.
- [x] Registrar evidências e limitações pelo procedimento oficial, sem transportar contagens antigas como resultado do checkout.

## Aceite e validação

Aceites automatizados e oficiais/nativos estão separados; matriz residual inteira tem resultado, termos têm decisão registrada e nenhum critério obrigatório pendente fecha F03.

- **Automatizável:** executar testes relevantes de comportamento/falha quando houver alteração de código e os checks das regras comuns. Para trabalho somente documental, verificar links e diff; não alegar testes do produto.
- **Real/nativo:** executar os cenários reais especificados nesta tarefa com ambiente identificado; separar MongoDB/modelo/runtime oficial de mocks e desktop nativo de Headless. Quando a tarefa apenas prepara uma matriz ou reconcilia evidências, não apresentar essa preparação como homologação.
- **Conclusão:** todos os critérios obrigatórios desta tarefa devem estar aprovados e vinculados às entregas oficiais. Critério inaplicável exige justificativa; falho, ignorado ou não exercitado permanece aberto.

## Registro de execução

`CopilotSessionEventContractTests` e `CopilotEventReplayTests` cobrem zero explícito, contagens ausentes, parcialidade e rejeição de métricas tardias. `AgentCopilotConfirmationLayoutTests` e `AgentProposalReviewLayoutTests` geram PNGs Headless. O pipeline de publicação já gera SBOM por RID e verifica avisos e arquivos soltos. A guarda `VerifyCopilotCliNotBundled` verifica os itens do single-file antes de gerar o executável.

Para reproduzir a prova negativa da guarda, usar os parâmetros `win-x64` do [workflow de release](../../.github/workflows/release.yml) em uma pasta descartável. Por um arquivo `.targets` temporário, adicionar um `ResolvedFileToPublish` chamado `fixture/copilot-runtime.exe` imediatamente antes de `_ComputeFilesToBundle`. No ensaio, esse arquivo era texto inerte e o publish falhou com o diagnóstico da nova guarda. A mesma publicação sem injeção passou.

Rodada de 16/11/2026 no Windows x64, snapshot `441d3e3` com alterações locais da fase. Comandos e totais no [registro da rodada](../../docs/MVP/fases/fase-03-v0.12.0.md#rodada-de-implementação).

### Validação manual do responsável

O [aceite de 16/11/2026](../../docs/MVP/fases/fase-03-v0.12.0.md#rodada-de-implementação) abrange a fase. Os passos abaixo compõem o roteiro de reprodução. Os registros técnicos mantêm os resultados observados nas rodadas documentadas.

Em Windows e Linux nativos, revisar telas de conta, modelo, permissões, contexto, proposta, criação, erro e recuperação em temas, idiomas e dimensões do design system. Conferir foco, teclado/IME, rolagem e leitor de tela. Auditar os quatro pacotes em staging limpo, incluindo o conteúdo do single-file, SBOM, hashes, MIT/notices, transitivas e nativos. Registrar o responsável e a decisão de termos conforme a [distribuição](../../docs/MVP/07-distribuicao-e-suporte.md).

Registrar ambiente, versões, esperado e observado, resultado por cenário e evidência sanitizada.
