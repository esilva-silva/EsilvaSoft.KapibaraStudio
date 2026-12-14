# Política das ferramentas

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-02-004](../tasks/fase-02/OC-02-004-proteger-autorizacao-das-ferramentas.md) · [OC-10-001](../tasks/fase-10/OC-10-001-separar-catalogo-de-ferramentas.md) · [OC-10-006](../tasks/fase-10/OC-10-006-revisar-isolamento-de-providers.md)

O [contrato de tools](../../MVP/contratos/tools-agentes.md) prevalece. Permitir metadados e índices comuns e Atlas Search conforme política. Documentos, erros e logs somente de execução humana já capturada. Proibir consulta direta a documentos e toda escrita MongoDB por tools mesmo com aprovação. Não iniciar inferência ou atualização de schema pela ferramenta.

Conferir principal, turno, escopo e expiração antes do despacho e na entrega. Provar a recusa com doubles que contam efeitos. Preservar composição de providers adiados. Não criar autenticação paralela.

**Referências na revisão inicial** — [AgentToolRegistry](../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/AgentToolRegistry.cs) · [AgentToolRegistryGateTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentToolRegistryGateTests.cs) · [AgentToolRegistryTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentToolRegistryTests.cs) · [CopilotSubscriptionAgentSession](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure.Agents/Copilot/CopilotSubscriptionAgentSession.cs) · [CopilotSessionIsolationTests](../../../tests/EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests/Copilot/CopilotSessionIsolationTests.cs).
