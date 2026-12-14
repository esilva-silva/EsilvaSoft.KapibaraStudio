# Fase 03 — Piloto de contratos de atualização

[Roteiro](../ROADMAP.md) · [Fases](README.md) · [Checklist](../CHECKLIST.md)

Extrair cinco tipos e verificar armazenamento. Preservar IAppUpdateService e ApplicationOperationScope em Application. Não instalar atualizações.

**Entrada** — Exigir evidências de [OC-02-008](../tasks/fase-02/OC-02-008-proteger-localizacao-dinamica.md). A ordem abaixo é sugerida para uma pessoa. Para trabalho independente, respeitar as dependências de cada ficha.

| Tarefa | Entrega | Prova de saída |
| --- | --- | --- |
| [OC-03-001](../tasks/fase-03/OC-03-001-mapear-contratos.md) | Mapear contratos | Cinco tipos mapeados com AppVersion, LinuxPackageManager e AppUpdateRelease em Core |
| [OC-03-002](../tasks/fase-03/OC-03-002-caracterizar-comportamento.md) | Caracterizar comportamento | Só pacote verificado e fechado chega ao commit e descarte preserva outra transação |
| [OC-03-003](../tasks/fase-03/OC-03-003-criar-projeto-abstractions.md) | Criar projeto Abstractions | Restauração com locks aplicáveis e sem infraestrutura |
| [OC-03-004](../tasks/fase-03/OC-03-004-extrair-tipos.md) | Extrair tipos | Uma definição por tipo, mesma nulabilidade, valores de enum e IDisposable |
| [OC-03-005](../tasks/fase-03/OC-03-005-atualizar-consumidores.md) | Atualizar consumidores | Resolução usa armazenamento original e aplicação gerenciada não prepara pacote |
| [OC-03-006](../tasks/fase-03/OC-03-006-validar-piloto.md) | Validar piloto | Nenhum ciclo ou mudança de assinatura e instalação continua posterior ao encerramento |

**Encerramento** — Conferir as 6 fichas e anexar evidências sanitizadas ao [registro](../evidencias/README.md). Se faltar uma prova, manter a fase aberta. Próxima fase — [Projetos de abstrações](fase-04.md).
