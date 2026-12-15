---
name: kapibara-write-nunit
description: "Criar testes NUnit ou converter exceções verificadas no KapibaraStudio. Use em tarefas de estrategia nunit."
---

# Criar testes NUnit ou converter exceções verificadas

Use com uma tarefa ou um lote delimitado do EsilvaSoft.KapibaraStudio. Identifique a revisão e o comportamento que deve sobreviver à mudança. Uma revisão por si só não autoriza edição.

1. Confirme framework, atributos de exclusão, projeto e suíte responsável antes da conversão.
2. Modele entradas válidas e negativas observando resultado público, eventos e efeitos proibidos. Use relógio ou barreira controlável.
3. Compare descoberta antes e depois. Use HTTP falso e preserve Explicit e LocalModelIntegration nos casos reais.

**Entrega esperada** — Cenários, filtro, quantidade executada e regressão capturada. Identifique cenários ainda sem comprovação.

## Subagentes

**Responsável** Sol · **Revisão** Astra

A dupla padrão cobre cobertura de casos negativos e isolamento das fixtures. Se houver uma [tarefa OC](../../tasks/README.md#subagentes), use os responsáveis indicados na ficha. Quem conduz entrega as provas e limitações. Quem revisa confronta o resultado com o aceite.

## Referências locais

- [Procedimento específico](../../05-Testes/estrategia-nunit.md) e [invariantes](../../../MVP/03-arquitetura-e-invariantes.md).
- Exemplo na revisão inicial em [IAgentProvider](../../../../src/Abstractions/EsilvaSoft.KapibaraStudio.Agents.Abstractions/IAgentProvider.cs).
- Tarefas aplicáveis — [OC-00-005](../../tasks/fase-00/OC-00-005-localizar-lacunas-de-testes.md), [OC-02-001](../../tasks/fase-02/OC-02-001-caracterizar-contratos-de-dominio.md), [OC-02-005](../../tasks/fase-02/OC-02-005-proteger-identidade-bson.md), [OC-03-002](../../tasks/fase-03/OC-03-002-caracterizar-comportamento.md), [OC-09-004](../../tasks/fase-09/OC-09-004-verificar-paridade-de-formatos.md).
