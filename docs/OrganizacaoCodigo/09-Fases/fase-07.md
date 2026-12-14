# Fase 07 — Infraestrutura e persistência

[Roteiro](../ROADMAP.md) · [Fases](README.md) · [Checklist](../CHECKLIST.md)

Separar persistência, operações e recuperação. Proprietário LiteDB único, BSON, UUID, confirmações e auditoria preservados. Usar dados descartáveis.

**Entrada** — Exigir evidências de [OC-06-008](../tasks/fase-06/OC-06-008-revisar-erros-de-aplicacao.md). A ordem abaixo é sugerida para uma pessoa. Para trabalho independente, respeitar as dependências de cada ficha.

| Tarefa | Entrega | Prova de saída |
| --- | --- | --- |
| [OC-07-001](../tasks/fase-07/OC-07-001-isolar-banco-local.md) | Isolar banco local | Um arquivo tem uma conexão e reabrir base migrada é idempotente |
| [OC-07-002](../tasks/fase-07/OC-07-002-proteger-sessao-persistida.md) | Proteger sessão persistida | Falha de persistência aparece e rascunhos respeitam opção geral, perfil e JSON |
| [OC-07-003](../tasks/fase-07/OC-07-003-isolar-gravacao-de-perfil.md) | Isolar gravação de perfil | Recuperação não perde referência anterior válida nem registra segredo |
| [OC-07-004](../tasks/fase-07/OC-07-004-separar-exportacao-de-bancos.md) | Separar exportação de bancos | Cancelamento não apresenta pacote incompleto como concluído e preserva definições |
| [OC-07-005](../tasks/fase-07/OC-07-005-separar-previa-de-importacao.md) | Separar prévia de importação | Prévia inválida não escreve e identifica o item incompatível |
| [OC-07-006](../tasks/fase-07/OC-07-006-isolar-retomada-de-importacao.md) | Isolar retomada de importação | Divergência bloqueia retomada e falha parcial conserva progresso confirmado |
| [OC-07-007](../tasks/fase-07/OC-07-007-revisar-mutacoes-e-indices.md) | Revisar mutações e índices | Destino inválido ou confirmação ausente impede despacho e cancelamento não promete rollback |
| [OC-07-008](../tasks/fase-07/OC-07-008-conservar-limites-do-console.md) | Conservar limites do Console | Limites continuam ativos e recuperar Script ou Agregação não dispara execução nem mongosh |

**Encerramento** — Conferir as 8 fichas e anexar evidências sanitizadas ao [registro](../evidencias/README.md). Se faltar uma prova, manter a fase aberta. Próxima fase — [Desktop e MVVM](fase-08.md).
