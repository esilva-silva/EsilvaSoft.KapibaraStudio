---
name: kapibara-review-performance
description: "Medir recursos e desempenho localmente no KapibaraStudio. Use em tarefas de desempenho e recursos."
---

# Medir recursos e desempenho localmente

Use com uma tarefa ou um lote delimitado do EsilvaSoft.KapibaraStudio. Identifique a revisão e o comportamento que deve sobreviver à mudança. Uma revisão por si só não autoriza edição.

1. Fixe hardware, backend, build, entrada sintética e cenário de referência.
2. Compare caminho anterior e novo após aquecimento, repetindo cargas pequenas e grandes com a mesma instrumentação.
3. Relate dispersão, pico e alocações sem inferir ganho com amostra única. Nunca execute benchmarks em CI ou release.

**Entrega esperada** — Relatório local reproduzível com custo e limitações. Identifique cenários ainda sem comprovação.

## Subagentes

**Responsável** Sol · **Revisão** Astra

A dupla padrão cobre comparabilidade das medições locais e limitações dos resultados. Se houver uma [tarefa OC](../../tasks/README.md#subagentes), use os responsáveis indicados na ficha. Quem conduz entrega as provas e limitações. Quem revisa confronta o resultado com o aceite.

## Referências locais

- [Procedimento específico](../../07-Qualidade/desempenho-e-recursos.md) e [invariantes](../../../MVP/03-arquitetura-e-invariantes.md).
- Exemplo na revisão inicial em [MongoDatabaseExportImportService](../../../../src/EsilvaSoft.KapibaraStudio.Infrastructure/MongoDatabaseExportImportService.cs).
- Tarefas aplicáveis — [OC-11-004](../../tasks/fase-11/OC-11-004-medir-custo-de-grandes-volumes.md).
