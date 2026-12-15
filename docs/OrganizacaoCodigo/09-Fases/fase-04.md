# Fase 04 — Projetos de abstrações

[Roteiro](../ROADMAP.md) · [Fases](README.md) · [Checklist](../CHECKLIST.md)

Isolar assinaturas compartilhadas. Demonstrar consumidor e ausência de ciclos antes de criar projeto.

**Entrada** — Exigir evidências de [OC-03-006](../tasks/fase-03/OC-03-006-validar-piloto.md). A ordem abaixo é sugerida para uma pessoa. Para trabalho independente, respeitar as dependências de cada ficha.

| Tarefa | Entrega | Prova de saída |
| --- | --- | --- |
| [OC-04-001](../tasks/fase-04/OC-04-001-isolar-operacoes-acompanhadas.md) | Isolar operações acompanhadas | Progresso, cancelamento e descarte continuam com o dono original sem expor ApplicationOperationService |
| [OC-04-002](../tasks/fase-04/OC-04-002-separar-contratos-de-conexoes.md) | Separar contratos de conexões | Perfil compatível não transporta segredo novo para consumidores |
| [OC-04-003](../tasks/fase-04/OC-04-003-separar-seguranca-e-segredos.md) | Separar segurança e segredos | Ausência e falha continuam distinguíveis sem expor handles nativos |
| [OC-04-004](../tasks/fase-04/OC-04-004-separar-contratos-de-sessao.md) | Separar contratos de sessão | Contrato preserva opt-outs e não aceita resultados nem credenciais como estado de sessão |
| [OC-04-005](../tasks/fase-04/OC-04-005-isolar-persistencia-compartilhada.md) | Isolar persistência compartilhada | Consumidor de recuperação independe de LiteDB e lê a versão anterior |
| [OC-04-006](../tasks/fase-04/OC-04-006-delimitar-portas-mongodb.md) | Delimitar portas MongoDB | Contratos preservam BSON e validação de destino sem expor cliente concreto |
| [OC-04-007](../tasks/fase-04/OC-04-007-delimitar-contratos-do-console.md) | Delimitar contratos do Console | Execuções humanas mantêm limites e não dependem do motor concreto |
| [OC-04-008](../tasks/fase-04/OC-04-008-dividir-contratos-de-inteligencia.md) | Dividir contratos de inteligência | Cada extração tem consumidor e nenhuma assinatura importa SDK, ONNX ou classe Desktop |
| [OC-04-009](../tasks/fase-04/OC-04-009-fechar-contratos-de-localizacao.md) | Fechar contratos de localização | Resolução independente de Avalonia e grafo dos doze contextos revisado |

**Encerramento** — Conferir as 9 fichas e anexar evidências sanitizadas ao [registro](../evidencias/README.md). Se faltar uma prova, manter a fase aberta. Próxima fase — [Um tipo por arquivo](fase-05.md).

As nove fichas foram aceitas em 14/12/2026. A revisão dos doze contextos registra os nove projetos de abstrações introduzidos, o reuso dos dois projetos Core especializados e a localização compartilhada por callbacks. [Evidência de encerramento](../evidencias/oc-04-009-2026-12-14-2f00200.md)
