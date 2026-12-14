---
name: kapibara-review-security
description: "Revisar segurança e privacidade de um fluxo no KapibaraStudio. Use em tarefas de modelo de ameacas."
---

# Revisar segurança e privacidade de um fluxo

Use com uma tarefa ou um lote delimitado do EsilvaSoft.KapibaraStudio. Identifique a revisão e o comportamento que deve sobreviver à mudança. Uma revisão por si só não autoriza edição.

1. Rastreie ativo, origem, autorização e destino com marcadores fictícios, sem buscar segredos reais.
2. Exercite recusa, cancelamento e erro via doubles. Tools de agente jamais consultam documentos nem escrevem no banco.
3. Confira logs, persistência e auditoria sanitizados. Mantenha autenticação oficial e não reutilize tokens.

**Entrega esperada** — Risco, controle observado, lacuna, severidade e teste de regressão. Identifique cenários ainda sem comprovação.

## Subagentes

**Responsável** Astra · **Revisão** Sol

A dupla padrão cobre recusas, limites de autorização e ausência de dados sensíveis nas saídas. Se houver uma [tarefa OC](../../tasks/README.md#subagentes), use os responsáveis indicados na ficha. Quem conduz entrega as provas e limitações. Quem revisa confronta o resultado com o aceite.

## Referências locais

- [Procedimento específico](../../04-Seguranca/modelo-de-ameacas.md) e [invariantes](../../../MVP/03-arquitetura-e-invariantes.md).
- Exemplo na revisão inicial em [IConnectionSecretStore](../../../../src/EsilvaSoft.KapibaraStudio.Application/IConnectionSecretStore.cs).
- Tarefas aplicáveis — [OC-00-007](../../tasks/fase-00/OC-00-007-mapear-dados-sensiveis.md), [OC-01-006](../../tasks/fase-01/OC-01-006-definir-fronteiras-de-seguranca.md), [OC-02-004](../../tasks/fase-02/OC-02-004-proteger-autorizacao-das-ferramentas.md), [OC-04-003](../../tasks/fase-04/OC-04-003-separar-seguranca-e-segredos.md), [OC-06-005](../../tasks/fase-06/OC-06-005-separar-politica-de-schema.md), [OC-07-003](../../tasks/fase-07/OC-07-003-isolar-gravacao-de-perfil.md), [OC-07-007](../../tasks/fase-07/OC-07-007-revisar-mutacoes-e-indices.md), [OC-07-008](../../tasks/fase-07/OC-07-008-conservar-limites-do-console.md), [OC-10-001](../../tasks/fase-10/OC-10-001-separar-catalogo-de-ferramentas.md), [OC-10-006](../../tasks/fase-10/OC-10-006-revisar-isolamento-de-providers.md), [OC-11-001](../../tasks/fase-11/OC-11-001-auditar-privacidade-ponta-a-ponta.md), [OC-11-002](../../tasks/fase-11/OC-11-002-revisar-arquivos-e-processos.md).
