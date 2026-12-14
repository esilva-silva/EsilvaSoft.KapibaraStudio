# Revisão orientada ao risco

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-11-006](../tasks/fase-11/OC-11-006-revisar-metricas-e-duplicacoes.md) · [OC-01-004](../tasks/fase-01/OC-01-004-fixar-criterios-de-decomposicao.md)

Ler o contrato do consumidor primeiro. Identificar o efeito externo, quem pode autorizá-lo e como uma falha fica visível. Conferir caminhos assíncronos, descarte, API, compatibilidade, nomes e tradução. Comparar o comportamento protegido antes e depois do diff.

Relatar arquivo, símbolo, cenário reproduzível, consequência e ajuste mínimo. Priorizar perda de dados, privacidade, regressão de contrato e autorização. Separar sugestão de estilo de risco funcional. Exigir justificativa quando um teste de proteção for modificado.

**Referências na revisão inicial** — [AgentToolRegistry](../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/AgentToolRegistry.cs) · [AgentArchitectureTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentArchitectureTests.cs) · [AgentToolRegistryTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentToolRegistryTests.cs).
