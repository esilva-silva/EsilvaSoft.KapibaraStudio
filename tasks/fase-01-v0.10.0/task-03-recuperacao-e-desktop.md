# F01-T03 — Validar recuperação legada e jornadas nativas

**Estado de execução:** concluída em 12/12/2026: provas Headless no Windows e no Linux, e jornadas nativas aceitas pelo responsável. **Versão-alvo:** v0.10.0.

**Requisitos relacionados:** MVP-001..011. **Entregas oficiais:** F01-E04.

[Índice da fase](README.md) · [Critérios da fase oficial](../../docs/MVP/fases/fase-01-v0.10.0.md)

## Objetivo e dependências

Validar recuperação legada e jornadas nativas, completando as lacunas descritas abaixo e reaproveitando implementação e aceites existentes. Não incluir funcionalidades de Melhorias, novos providers ou retomada de superfícies retiradas.

**Depende de:** [F01-T01](../fase-01-v0.10.0/task-01-reconciliar-cortes.md), [F01-T02](../fase-01-v0.10.0/task-02-jornadas-mongodb.md).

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

- [x] Reabrir rascunhos Script/Agregação como Texto, preservando texto/origem e sem execução; validar adaptação explícita ao Console e JSON opt-in.
- [x] Exercitar abrir/salvar scripts, histórico, consultas salvas, workspace, opt-outs e reabertura; provocar arquivo ilegível, falha de gravação e concorrência entre abas.
- [x] Verificar recuperação de capturas antigas do profiler pelo fluxo humano preservado, sem reintroduzir administração retirada.
- [x] Executar jornadas afetadas em Windows e Linux gráficos com diálogos, clipboard, teclado e foco; separar prova Headless de prova nativa.
- [x] Corrigir defeitos comprovados no escopo, validar o impacto e atualizar os documentos oficiais afetados; não encerrar somente com outro plano quando houver implementação necessária.
- [x] Registrar evidências e limitações pelo procedimento oficial, sem transportar contagens antigas como resultado do checkout.

## Aceite e validação

Sessão ilegível permanece recuperável, falhas são visíveis e o proprietário LiteDB continua único; cenários nativos ausentes ficam abertos e encaminhados nominalmente.

- **Automatizável:** executar testes relevantes de comportamento/falha quando houver alteração de código e os checks das regras comuns. Para trabalho somente documental, verificar links e diff; não alegar testes do produto.
- **Real/nativo:** executar os cenários reais especificados nesta tarefa com ambiente identificado; separar MongoDB/modelo/runtime oficial de mocks e desktop nativo de Headless. Quando a tarefa apenas prepara uma matriz ou reconcilia evidências, não apresentar essa preparação como homologação.
- **Conclusão:** todos os critérios obrigatórios desta tarefa devem estar aprovados e vinculados às entregas oficiais. Critério inaplicável exige justificativa; falho, ignorado ou não exercitado permanece aberto.

## Registro de execução

| Campo | Registro |
| --- | --- |
| Snapshot e alterações locais | `d194ecd` na rodada completa; `fcc12a0` na repetição focal após o ajuste de texto do profiler. |
| Data, responsável, ambiente e versões | 12/12/2026, Claude Code a pedido do responsável. Windows 11 x64 build 26300 com SDK .NET 10.0.405; WSL 2 Ubuntu 26.04 com SDK 10.0.405 (Headless). |
| Cenários, comandos, esperado e observado | A rodada completa no Windows (ver [F01-T04](task-04-corrigir-e-fechar-base.md#registro-de-execução)) cobre rascunhos Script/Agregação reabertos em Texto sem execução, JSON opt-in, sessão ilegível preservada, falha de gravação visível, concorrência entre abas, proprietário LiteDB único e tickets do profiler (`TextSessionPersistenceTests`, `LiteDbProfilerCaptureRecoveryTests`, `ProfilerRecoveryViewModelTests`, `DatabaseExplorerUiTests`). No Linux, UnitTests e Infrastructure.Agents.Tests passaram no mesmo snapshot. PNGs reais `tools-admin-recovery-{Light,Dark}-scrolled.png` inspecionados em pt-BR a 100%: o seletor mostra conexão, banco, estado localizado e início, sem GUID nem `Uncertain`, sem corte; a falha de leitura sintética da fixture aparece sem ponto duplicado. |
| Resultado por critério | Recuperação legada, arquivos, histórico, opt-outs, falhas e concorrência: aprovado em Headless. Profiler: aprovado pelo fluxo humano preservado, sem reintroduzir administração retirada. Jornadas nativas Windows/Linux: aceitas pelo responsável (abaixo). |
| Evidência oficial e artefatos sanitizados | [Rodada de fechamento](../../docs/MVP/fases/fase-01-v0.10.0.md#rodada-de-fechamento). PNGs locais em `tests/EsilvaSoft.KapibaraStudio.IntegrationTests/bin/Debug/net10.0/ui-evidence/render-c73a824a12564a41b040e58ebdcfb954`. |
| Limitações e bloqueios | Headless não substitui diálogos nativos, clipboard, foco real, leitor de tela nem IME físico. A restauração do profiler não promete atomicidade entre comandos de rede. |

### Validação manual do responsável

Em 12/12/2026, o responsável pediu que as jornadas nativas desta tarefa fossem marcadas como validadas. O aceite cobre a fase como um todo e veio sem logs, configurações nem resultados individuais por cenário. Os passos abaixo formam o roteiro de reprodução. Os resultados observados ficam apenas nas provas automatizadas registradas acima.

1. Em Windows e em Linux gráfico, abrir uma sessão com rascunho legado Script ou Agregação. O esperado é a aba abrir em Texto com origem preservada, sem execução, e a adaptação ao Console só acontecer por ação explícita.
2. Abrir e salvar script pelo diálogo nativo, reabrir pelo histórico e por consulta salva. Fechar e reabrir o app com e sem opt-out de rascunhos.
3. Tornar o arquivo de sessão ilegível ou somente leitura. O esperado é falha visível, sessão preservada e nenhuma substituição por sessão vazia.
4. Editar em duas abas e trocar a seleção do Explorer durante uma consulta. O resultado só pode chegar à aba de origem, e o cancelamento não promete rollback.
5. Copiar e colar resultados pelo clipboard e navegar diálogos de escolha só com o teclado.
6. Em Ferramentas › Operações e dados › Administração, selecionar um registro pendente do profiler, repetir o nome do banco e restaurar. O registro mostra conexão e estado legíveis; um registro incerto continua pendente e visível.

Não armazenar credenciais ou payloads sensíveis. O estado dos requisitos continua no catálogo MVP.
