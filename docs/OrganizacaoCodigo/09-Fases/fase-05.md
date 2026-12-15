# Fase 05 — Um tipo por arquivo

[Roteiro](../ROADMAP.md) · [Fases](README.md) · [Checklist](../CHECKLIST.md)

Transformar parciais manuais em colaboradores. Manter só a declaração manual exigida por gerador. Evitar ampliar visibilidade.

**Entrada** — Exigir evidências de [OC-04-009](../tasks/fase-04/OC-04-009-fechar-contratos-de-localizacao.md). A ordem abaixo é sugerida para uma pessoa. Para trabalho independente, respeitar as dependências de cada ficha.

| Tarefa | Entrega | Prova de saída |
| --- | --- | --- |
| [OC-05-001](../tasks/fase-05/OC-05-001-separar-tipos-do-dominio.md) | Separar tipos do domínio | Arquivos nomeados pelos tipos e mesmos códigos canônicos inclusive fallback |
| [OC-05-002](../tasks/fase-05/OC-05-002-desagrupar-tipos-de-aplicacao.md) | Desagrupar tipos de aplicação | Contratos de sugestões compilam com igualdade e desconstrução preservadas |
| [OC-05-003](../tasks/fase-05/OC-05-003-separar-auxiliares-de-infraestrutura.md) | Separar auxiliares de infraestrutura | Relatório conserva identidade e ordem sem tornar o rastreador público |
| [OC-05-004](../tasks/fase-05/OC-05-004-separar-estados-de-agentes.md) | Separar estados de agentes | Nenhum estado mutável é compartilhado entre sessões |
| [OC-05-005](../tasks/fase-05/OC-05-005-separar-tipos-de-apresentacao.md) | Separar tipos de apresentação | Tipos referidos em XAML resolvem e mudanças de propriedade permanecem observáveis |
| [OC-05-006](../tasks/fase-05/OC-05-006-separar-doubles-de-testes.md) | Separar doubles de testes | Repetição em ordem diferente conserva contagens, descarte e resultado |
| [OC-05-007](../tasks/fase-05/OC-05-007-recompor-parciais-de-persistencia.md) | Recompor parciais de persistência | Uma declaração manual e um encerramento do banco por contêiner |
| [OC-05-008](../tasks/fase-05/OC-05-008-recompor-parciais-de-interface.md) | Recompor parciais de interface | Bindings do shell, foco e comandos preservados sem fragmentação manual |
| [OC-05-009](../tasks/fase-05/OC-05-009-recompor-parciais-de-agentes.md) | Recompor parciais de agentes | Uma declaração manual do registro e nenhum caminho contorna a política |
| [OC-05-010](../tasks/fase-05/OC-05-010-concluir-varredura-de-tipos.md) | Concluir varredura de tipos | Zero violações residuais, com geração comprovada e oito identidades públicas preservadas conforme [ADR-OC-003](../08-Decisoes/ADR-OC-003.md) |

**Encerramento** — Conferir as 10 fichas e anexar evidências sanitizadas ao [registro](../evidencias/README.md). Se faltar uma prova, manter a fase aberta. Próxima fase — [Serviços de aplicação](fase-06.md).
