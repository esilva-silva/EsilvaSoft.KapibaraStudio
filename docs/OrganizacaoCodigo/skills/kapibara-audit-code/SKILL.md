---
name: kapibara-audit-code
description: "Inventariar código e dívida técnica no KapibaraStudio. Use em tarefas de inventario classes."
---

# Inventariar código e dívida técnica

Use com uma tarefa ou um lote delimitado do EsilvaSoft.KapibaraStudio. Identifique a revisão e o comportamento que deve sobreviver à mudança. Uma revisão por si só não autoriza edição.

1. Fixe HEAD, raízes rastreadas e configurações de compilação. Leia os projetos antes de contar arquivos.
2. Use Roslyn para separar declarações, símbolos e código gerado. Inclua delegates, arquivos sem tipos e classes aninhadas.
3. Compare com o levantamento por caminho. Não deduza cobertura de execução pela existência de fixtures.

**Entrega esperada** — Tabela reproduzível com revisão, unidade, desvio e ponto de verificação. Identifique cenários ainda sem comprovação.

## Subagentes

**Responsável** Luna · **Revisão** Sol

A dupla padrão cobre contagens, caminhos rastreados e divergências entre revisões. Se houver uma [tarefa OC](../../tasks/README.md#subagentes), use os responsáveis indicados na ficha. Quem conduz entrega as provas e limitações. Quem revisa confronta o resultado com o aceite.

## Referências locais

- [Procedimento específico](../../01-Diagnostico/inventario-classes.md) e [invariantes](../../../MVP/03-arquitetura-e-invariantes.md).
- Exemplo na revisão inicial em [App](../../../../src/EsilvaSoft.KapibaraStudio.Desktop/App.AgentAccountOperations.cs).
- Tarefas aplicáveis — [OC-00-001](../../tasks/fase-00/OC-00-001-mapear-projetos-e-referencias.md), [OC-00-002](../../tasks/fase-00/OC-00-002-contar-declaracoes-com-roslyn.md), [OC-00-003](../../tasks/fase-00/OC-00-003-identificar-parciais-manuais.md), [OC-00-008](../../tasks/fase-00/OC-00-008-priorizar-divida-por-contexto.md).
