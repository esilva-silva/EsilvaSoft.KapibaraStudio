---
name: kapibara-validate-task
description: "Conferir aceite e evidências de uma tarefa no KapibaraStudio. Use em tarefas de criterios de aceite."
---

# Conferir aceite e evidências de uma tarefa

Use com uma tarefa ou um lote delimitado do EsilvaSoft.KapibaraStudio. Identifique a revisão e o comportamento que deve sobreviver à mudança. Uma revisão por si só não autoriza edição.

1. Confirme ID, dependências e limites do lote. Leia o diff e os contratos que ele afeta.
2. Ligue cada critério a comando, ambiente, resultado e artefato sanitizado. Separe execução automatizada de validação manual.
3. Verifique links e escopo no Git. Mantenha bloqueio quando faltar prova e registre o próximo passo.

**Entrega esperada** — Parecer por critério e estado justificado sem promover fase do MVP. Identifique cenários ainda sem comprovação.

## Subagentes

**Responsável** Luna · **Revisão** Astra

A dupla padrão cobre rastreabilidade dos critérios, resultados e bloqueios. Se houver uma [tarefa OC](../../tasks/README.md#subagentes), use os responsáveis indicados na ficha. Quem conduz entrega as provas e limitações. Quem revisa confronta o resultado com o aceite.

## Referências locais

- [Procedimento específico](../../07-Qualidade/criterios-de-aceite.md) e [invariantes](../../../MVP/03-arquitetura-e-invariantes.md).
- Exemplo na revisão inicial em [AppVersion](../../../../src/EsilvaSoft.KapibaraStudio.Core/AppVersion.cs).
- Tarefas aplicáveis — [OC-01-007](../../tasks/fase-01/OC-01-007-registrar-estrategia-de-compatibilidade.md), [OC-03-006](../../tasks/fase-03/OC-03-006-validar-piloto.md), [OC-12-002](../../tasks/fase-12/OC-12-002-executar-regressao-nunit.md), [OC-12-005](../../tasks/fase-12/OC-12-005-consolidar-evidencias.md).
