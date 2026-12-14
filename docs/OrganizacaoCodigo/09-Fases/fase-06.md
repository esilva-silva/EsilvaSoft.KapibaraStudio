# Fase 06 — Serviços de aplicação

[Roteiro](../ROADMAP.md) · [Fases](README.md) · [Checklist](../CHECKLIST.md)

Isolar políticas dos adaptadores. Conservar destino e opções capturados antes do primeiro await.

**Entrada** — Exigir evidências de [OC-05-010](../tasks/fase-05/OC-05-010-concluir-varredura-de-tipos.md). A ordem abaixo é sugerida para uma pessoa. Para trabalho independente, respeitar as dependências de cada ficha.

| Tarefa | Entrega | Prova de saída |
| --- | --- | --- |
| [OC-06-001](../tasks/fase-06/OC-06-001-extrair-preparacao-de-solicitacoes.md) | Extrair preparação de solicitações | Trocar perfil durante espera não muda banco, coleção, texto ou opções enviados |
| [OC-06-002](../tasks/fase-06/OC-06-002-isolar-historico-de-consultas.md) | Isolar histórico de consultas | Reabrir em outra cultura não altera instante ou associação ao perfil |
| [OC-06-003](../tasks/fase-06/OC-06-003-decompor-acompanhamento-de-operacoes.md) | Decompor acompanhamento de operações | Há um estado terminal por operação sem progresso tardio após descarte |
| [OC-06-004](../tasks/fase-06/OC-06-004-isolar-coordenacao-de-profiler.md) | Isolar coordenação de profiler | Falha de restauração continua visível e mantém dados para recuperação |
| [OC-06-005](../tasks/fase-06/OC-06-005-separar-politica-de-schema.md) | Separar política de schema | Opt-out bloqueia aprendizado e ferramenta de agente não inicia amostragem |
| [OC-06-006](../tasks/fase-06/OC-06-006-isolar-sugestoes-assincronas.md) | Isolar sugestões assíncronas | Resposta de revisão superada é descartada mesmo quando chega por último |
| [OC-06-007](../tasks/fase-06/OC-06-007-revisar-composicao-de-servicos.md) | Revisar composição de serviços | Workspace compartilhado e recursos de abas independentes até encerramento |
| [OC-06-008](../tasks/fase-06/OC-06-008-revisar-erros-de-aplicacao.md) | Revisar erros de aplicação | Interface consegue retraduzir mensagem sem perder causa nem revelar dados |

**Encerramento** — Conferir as 8 fichas e anexar evidências sanitizadas ao [registro](../evidencias/README.md). Se faltar uma prova, manter a fase aberta. Próxima fase — [Infraestrutura e persistência](fase-07.md).
