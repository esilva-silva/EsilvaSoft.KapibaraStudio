# F01-T04 — Corrigir regressões e fechar a base

**Estado de execução:** concluída em 12/12/2026, com as correções, a rodada final e o fechamento documental registrados abaixo. **Versão-alvo:** v0.10.0.

**Requisitos relacionados:** MVP-001..011. **Entregas oficiais:** F01-E04.

[Índice da fase](README.md) · [Critérios da fase oficial](../../docs/MVP/fases/fase-01-v0.10.0.md)

## Objetivo e dependências

Corrigir regressões e fechar a base, completando as lacunas descritas abaixo e reaproveitando implementação e aceites existentes. Não incluir funcionalidades de Melhorias, novos providers ou retomada de superfícies retiradas.

**Depende de:** [F01-T01](../fase-01-v0.10.0/task-01-reconciliar-cortes.md), [F01-T02](../fase-01-v0.10.0/task-02-jornadas-mongodb.md), [F01-T03](../fase-01-v0.10.0/task-03-recuperacao-e-desktop.md).

**Gate da fase:** Base funcional existente e cortes registrados pela Task-R 1; não repetir a limpeza.

## Referências obrigatórias

- [Regras do repositório](../../AGENTS.md)
- [Regras comuns e comandos](../README.md#regras-comuns-de-validação)
- [Catálogo e estado](../../docs/MVP/02-requisitos-e-estado.md)
- [Arquitetura e invariantes](../../docs/MVP/03-arquitetura-e-invariantes.md)
- [Design system](../../docs/MVP/04-design-system.md)
- [Validação e evidências](../../docs/MVP/06-validacao-e-evidencias.md)
- [Baseline histórica](../../docs/MVP/09-baseline-de-validacao.md)
- [Inventário de cortes](../../docs/Remover/inventario-tecnico.md)
- [Evidências da Task-R 1](../../docs/Remover/TODO.md)

## Execução

- [x] Corrigir apenas defeitos comprovados pelas tarefas da fase, incluindo polimento do estado técnico de recuperação quando aplicável; preservar providers e contratos compartilhados.
- [x] Adicionar regressões significativas e repetir cenários afetados; alterações visuais exigem PNGs reais inspecionados conforme design system.
- [x] Atualizar catálogo, guia e documentos afetados com evidência final; associar cada critério de F01-E04 ao resultado, sem encerrar pendência real por transferência para F05.
- [x] Corrigir defeitos comprovados no escopo, validar o impacto e atualizar os documentos oficiais afetados; não encerrar somente com outro plano quando houver implementação necessária.
- [x] Registrar evidências e limitações pelo procedimento oficial, sem transportar contagens antigas como resultado do checkout.

## Aceite e validação

F01-E04 só fecha com os critérios obrigatórios afetados aprovados; a preparação de IA pode avançar com base/contexto seguros comprovados, sem declarar toda a fase concluída.

- **Automatizável:** executar testes relevantes de comportamento/falha quando houver alteração de código e os checks das regras comuns. Para trabalho somente documental, verificar links e diff; não alegar testes do produto.
- **Real/nativo:** executar os cenários reais especificados nesta tarefa com ambiente identificado; separar MongoDB/modelo/runtime oficial de mocks e desktop nativo de Headless. Quando a tarefa apenas prepara uma matriz ou reconcilia evidências, não apresentar essa preparação como homologação.
- **Conclusão:** todos os critérios obrigatórios desta tarefa devem estar aprovados e vinculados às entregas oficiais. Critério inaplicável exige justificativa; falho, ignorado ou não exercitado permanece aberto.

## Registro de execução

| Campo | Registro |
| --- | --- |
| Snapshot e alterações locais | Branch `claude/finalize-phase-01-v0-10-0-fb6030`. Rebase sobre o `master` local, que já trazia `392e2c6` (opção B do agente fixada em revisão de 40 caracteres). Commits `d194ecd` e `fcc12a0`, rebaseados por último sobre `80619ea` (alteração só documental do `master`); a árvore de código é a mesma das rodadas. |
| Data, responsável, ambiente e versões | 12/12/2026, Claude Code a pedido do responsável. Windows 11 x64 build 26300 com SDK .NET 10.0.405; WSL 2 Ubuntu 26.04 com SDK 10.0.405 e `mongod` 8.0.32. |
| Cenários, comandos, esperado e observado | Rodada inicial no Windows em `c8acb89`: 24 falhas de integração. Delas, 21 vinham do `AgentModelPublications.OptionBRevision = "REVISION_B_PENDING"`, que fazia o catálogo padrão do Hugging Face recusar a construção e derrubava a composição de inicialização; o problema já estava corrigido em `392e2c6` no `master`. Outra era o teste do Claude Code bloqueado pelas variáveis da sessão Claude Code que executava a suíte, um bloqueio correto do produto. A última era um lock transitório de `WORKSPACE-LOG.DB.tmp`, já documentado. Correções desta tarefa: o seletor de recuperação do profiler deixou de exibir `ProfileId` e o estado bruto e passou a mostrar conexão, banco, estado localizado nos quatro idiomas e início (`d194ecd`); a falha de leitura perdeu o ponto duplicado (`fcc12a0`). Regressões em `ProfilerRecoveryViewModelTests`. |
| Resultado por critério | Rodada final no Windows (`d194ecd`): restore locked aprovado, build sem avisos e sem erros. `dotnet test EsilvaSoft.KapibaraStudio.slnx --no-build --no-restore` sem `ANTHROPIC_BASE_URL`: Agents **403/403**, UnitTests **3.929 aprovados / 20 ignorados**, IntegrationTests **1.205 aprovados / 20 ignorados / 2 falhas**. As duas falhas passaram ao repetir: o teste do Claude Code passou num shell sem as variáveis `ANTHROPIC_*`/`CLAUDE*` da sessão, e `MatchingChecksumCannotStageAnInvalidWindowsImage("win-x64",Unknown)` (diretório residual em `updates`) passou em cinco repetições do conjunto do updater (62 aprovados, 1 ignorado cada). Repetição focal em `fcc12a0`: build sem avisos, 39 testes unitários de profiler e localização e 5 de integração de UI e profiler aprovados (2 ignorados opt-in). Linux: build sem avisos, UnitTests 3.929/20 ignorados, Agents 403/403, MongoReal 12/12 executados. |
| Evidência oficial e artefatos sanitizados | TRX Windows `f01-close_net10.0_20261212091001.trx`, `f01-close-rerun*` e `f01-profiler*` em `tests/*/TestResults`. [Rodada de fechamento](../../docs/MVP/fases/fase-01-v0.10.0.md#rodada-de-fechamento). |
| Limitações e bloqueios | A intermitência do updater na suíte completa não foi reproduzida; ela pertence ao recorte da Fase 04 e fica registrada na [baseline](../../docs/MVP/09-baseline-de-validacao.md). Topologias SCRAM e mongos seguem sem fixture (F01-T02). Leitor de tela e IME físico não foram exercitados. |

Não armazenar credenciais ou payloads sensíveis. O estado dos requisitos continua no catálogo MVP.
