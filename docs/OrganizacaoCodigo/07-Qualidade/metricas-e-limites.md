# Limites orientativos de revisão

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-01-004](../tasks/fase-01/OC-01-004-fixar-criterios-de-decomposicao.md) · [OC-11-006](../tasks/fase-11/OC-11-006-revisar-metricas-e-duplicacoes.md)

| Medida | Objetivo | Revisão obrigatória |
| --- | --- | --- |
| Linhas por classe | ≤ 250 | > 400 |
| Linhas por método | ≤ 30 | > 50 |
| Parâmetros por método | ≤ 4 | > 6 |
| Dependências por construtor | ≤ 5 | > 7 |
| Complexidade ciclomática por método | ≤ 10 | > 15 |
| Níveis de aninhamento | ≤ 3 | > 4 |

Medir intervalo físico da declaração manual, incluindo linhas internas. Agregar partes pelo símbolo enquanto existirem. Contar dependências injetadas e parâmetros separadamente. Fixar analisador e versão para comparar complexidade e aninhamento. O tamanho do arquivo do inventário é apenas triagem.

Acima do limiar registrar motivo, risco, teste e decisão de manter ou decompor. Não esconder dependências em localizador de serviços nem dividir uma operação atômica para reduzir números.

**Referências na revisão inicial** — [AgentToolRegistry](../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/AgentToolRegistry.cs) · [AgentToolRegistryTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentToolRegistryTests.cs) · [AgentArchitectureTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentArchitectureTests.cs).
