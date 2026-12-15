---
name: kapibara-extract-abstractions
description: "Extrair interfaces e contratos compartilhados no KapibaraStudio. Use em tarefas de abstractions e contratos."
---

# Extrair interfaces e contratos compartilhados

Use com uma tarefa ou um lote delimitado do EsilvaSoft.KapibaraStudio. Identifique a revisão e o comportamento que deve sobreviver à mudança. Uma revisão por si só não autoriza edição.

1. Feche todas as assinaturas, incluindo parâmetros opcionais, genéricos, herança e tipos descartáveis.
2. Se aparecer um serviço concreto como ApplicationOperationScope, mantenha a porta na origem até inverter a dependência.
3. Mova o conjunto mínimo preservando nomes e identidade persistida. Compile consumidores e confira o registro DI.

**Entrega esperada** — Diff da API pública, consumidores recompilados e testes de contrato. Identifique cenários ainda sem comprovação.

## Subagentes

**Responsável** Sol · **Revisão** Astra

A dupla padrão cobre assinaturas públicas, compatibilidade e ciclos entre assemblies. Se houver uma [tarefa OC](../../tasks/README.md#subagentes), use os responsáveis indicados na ficha. Quem conduz entrega as provas e limitações. Quem revisa confronta o resultado com o aceite.

## Referências locais

- [Procedimento específico](../../02-Arquitetura/abstractions-e-contratos.md) e [invariantes](../../../MVP/03-arquitetura-e-invariantes.md).
- Exemplo na revisão inicial em [IConsoleDatabaseSession](../../../../src/Abstractions/EsilvaSoft.KapibaraStudio.Console.Abstractions/IConsoleDatabaseSession.cs).
- Tarefas aplicáveis — [OC-01-003](../../tasks/fase-01/OC-01-003-classificar-interfaces.md), [OC-03-001](../../tasks/fase-03/OC-03-001-mapear-contratos.md), [OC-03-004](../../tasks/fase-03/OC-03-004-extrair-tipos.md), [OC-04-001](../../tasks/fase-04/OC-04-001-isolar-operacoes-acompanhadas.md), [OC-04-002](../../tasks/fase-04/OC-04-002-separar-contratos-de-conexoes.md), [OC-04-005](../../tasks/fase-04/OC-04-005-isolar-persistencia-compartilhada.md), [OC-04-007](../../tasks/fase-04/OC-04-007-delimitar-contratos-do-console.md).
