# Fase 02 — Caracterização e guardas

[Roteiro](../ROADMAP.md) · [Fases](README.md) · [Checklist](../CHECKLIST.md)

Proteger comportamento antes de mover código. Usar fixtures isoladas sem alterar a seleção de CI ou goldens.

**Entrada** — Exigir evidências de [OC-01-007](../tasks/fase-01/OC-01-007-registrar-estrategia-de-compatibilidade.md). A ordem abaixo é sugerida para uma pessoa. Para trabalho independente, respeitar as dependências de cada ficha.

| Tarefa | Entrega | Prova de saída |
| --- | --- | --- |
| [OC-02-001](../tasks/fase-02/OC-02-001-caracterizar-contratos-de-dominio.md) | Caracterizar contratos de domínio | Versão anterior e artefato incompatível nunca são selecionados como atualização válida |
| [OC-02-002](../tasks/fase-02/OC-02-002-proteger-isolamento-de-abas.md) | Proteger isolamento de abas | Resultado tardio respeita origem e cancelar uma aba preserva a outra |
| [OC-02-003](../tasks/fase-02/OC-02-003-proteger-recuperacao-de-sessao.md) | Proteger recuperação de sessão | Falha é visível e sessão ilegível nunca é sobrescrita com estado vazio |
| [OC-02-004](../tasks/fase-02/OC-02-004-proteger-autorizacao-das-ferramentas.md) | Proteger autorização das ferramentas | Recusa não aciona adaptador de documentos mesmo com aprovação simulada |
| [OC-02-005](../tasks/fase-02/OC-02-005-proteger-identidade-bson.md) | Proteger identidade BSON | Tipo, bytes e representação configurada sobrevivem à conversão |
| [OC-02-006](../tasks/fase-02/OC-02-006-criar-guarda-de-dependencias.md) | Criar guarda de dependências | Fixture sintética detecta ciclo e SDK em assinatura indireta |
| [OC-02-007](../tasks/fase-02/OC-02-007-criar-guarda-de-tipos-por-arquivo.md) | Criar guarda de tipos por arquivo | Novo aninhamento, segundo tipo e fragmento manual falham sem penalizar geradores |
| [OC-02-008](../tasks/fase-02/OC-02-008-proteger-localizacao-dinamica.md) | Proteger localização dinâmica | Nome acessível e texto mudam juntos e o marcador de ausência continua visível |

**Encerramento** — Conferir as 8 fichas e anexar evidências sanitizadas ao [registro](../evidencias/README.md). Se faltar uma prova, manter a fase aberta. Próxima fase — [Piloto de contratos de atualização](fase-03.md).
