# Fase 1 — v0.10.0: Limpeza aprovada e base cotidiana

**Situação:** concluída. O responsável pediu o registro das jornadas nativas como validadas e o fechamento da fase em 12/12/2026. **Requisitos:** MVP-001..011.

## Execução por tarefas

[Índice e tarefas da fase](../../../tasks/fase-01-v0.10.0/README.md). Os checklists das tarefas acompanham execução; os requisitos e seu estado continuam no catálogo oficial. Evidências históricas não constituem nova execução.

## Objetivo e dependências

Inventariar caminhos a remover e dependências compartilhadas; implementar cortes aprovados com compatibilidade e correções da base, sem adiar a IA local por revisão ilimitada.

Dependências: Nenhuma; baseline funcional existente.

## Entregas TODO

- [x] F01-E01 — Registrar mapa de código/UI/DI/configuração/testes dos cortes, distinguindo contrato compartilhado e provider preservado.
- [x] F01-E02 — Tratar abertura/migração de rascunhos e sessões legados, com falha visível, recuperação e sem execução automática.
- [x] F01-E03 — Retirar superfícies e caminhos aprovados de administração pesada, modos separados e IA automática obsoleta, preservando Console/aggregate e invariantes.
- [x] F01-E04 — Revalidar jornadas MVP-001..011 afetadas e atualizar catálogo/guia com evidência e pendências nominais. [F01-T02](../../../tasks/fase-01-v0.10.0/task-02-jornadas-mongodb.md#registro-de-execução) · [F01-T03](../../../tasks/fase-01-v0.10.0/task-03-recuperacao-e-desktop.md#validação-manual-do-responsável) · [F01-T04](../../../tasks/fase-01-v0.10.0/task-04-corrigir-e-fechar-base.md#registro-de-execução)

## Rodada de fechamento

Em 12/12/2026, no Windows 11 x64 build 26300 com SDK .NET 10.0.405, o snapshot `d194ecd` passou em `dotnet restore EsilvaSoft.KapibaraStudio.slnx --locked-mode` e em `dotnet build EsilvaSoft.KapibaraStudio.slnx --no-restore`, sem avisos e sem erros. `dotnet test EsilvaSoft.KapibaraStudio.slnx --no-build --no-restore`, num processo sem `ANTHROPIC_BASE_URL`, aprovou 403 testes de agentes e 3.929 unitários (20 ignorados). A integração aprovou 1.205 testes, com 20 ignorados e 2 falhas. As duas passaram ao repetir: o teste do Claude Code estava bloqueado pelas variáveis da sessão Claude Code que executava a suíte, e o teste do updater falhou uma vez e passou em cinco repetições.

No WSL 2 Ubuntu 26.04 com SDK 10.0.405, o mesmo snapshot compilou sem avisos. UnitTests (3.929, 20 ignorados) e Agents (403) passaram. Os testes `MongoReal` contra `mongod` 8.0.32 descartável aprovaram os 12 executados. Os três que exigem replica set ou sharded com SCRAM não foram executados por falta da fixture `f05lab`.

A rodada inicial em `c8acb89` revelou o catálogo padrão de modelos quebrado por uma revisão provisória da opção B do agente, já corrigida em `392e2c6` no `master` e incorporada por rebase. A F01-T04 corrigiu a exibição técnica do ticket do profiler (`d194ecd`, `fcc12a0`), com PNGs reais em claro e escuro inspecionados.

Após a rodada, o responsável pediu que as jornadas nativas fossem marcadas como validadas. O aceite vale para a fase como um todo e veio sem logs nem resultados individuais por cenário; o roteiro está na [F01-T03](../../../tasks/fase-01-v0.10.0/task-03-recuperacao-e-desktop.md#validação-manual-do-responsável).

## Evidências existentes e pendências

Gestão de coleções/índices/views/validadores possui aceite funcional anterior; Console e aggregate permanecem. A Task-R 1 implementou compatibilidade e cortes com testes por lote, registrados no [inventário](../../Remover/inventario-tecnico.md) e [TODO](../../Remover/TODO.md). F01-E04 foi fechada em 12/12/2026 com MongoDB real standalone e aceite do responsável para as jornadas nativas. Topologias SCRAM e mongos, leitor de tela e IME físico seguem como pendências nominais da Fase 05.

## Critério de saída

Rascunho legado abre por tratamento compatível ou erro recuperável, sem descarte/execução. Só após essa prova retirar caminhos: UI/DI não os expõem, Console/aggregate continuam funcionais, providers adiados/contratos compartilhados permanecem e abrir coleção apenas prepara texto. Jornadas afetadas mantêm BSON, destino e confirmações.

Cada entrega aponta procedimento, esperado/observado e evidência no snapshot final conforme [validação](../06-validacao-e-evidencias.md). Requisitos afetados permanecem coerentes com [arquitetura](../03-arquitetura-e-invariantes.md), [design system](../04-design-system.md) e [estado](../02-requisitos-e-estado.md).

Separar aceite automatizável de serviços/modelos reais e Desktop nativo; cenário obrigatório pendente mantém a entrega aberta. Não repetir trabalho funcional já aceito sem regressão; completar lacunas do recorte atual.

## Limites

Não incluir novos providers, funcionalidades de Melhorias, administração retirada ou pesquisa completa de modelos. Não enfraquecer segurança/privacidade, fidelidade BSON, ownership LiteDB e isolamento de origem para obter aprovação. A versão acima é alvo documental, sem renumerar artefatos históricos.

Execução corrente: [TODO e evidências por lote](../../Remover/TODO.md). F01-E01 concluída por inspeção; F01-E02 e F01-E03 implementadas e validadas nos lotes L1–L5. F01-E04 foi concluída na [rodada de fechamento](#rodada-de-fechamento).
