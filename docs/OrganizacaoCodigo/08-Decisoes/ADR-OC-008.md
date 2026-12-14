# ADR-OC-008 — Autorização de agentes

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-02-004](../tasks/fase-02/OC-02-004-proteger-autorizacao-das-ferramentas.md) · [OC-10-001](../tasks/fase-10/OC-10-001-separar-catalogo-de-ferramentas.md)

**Estado** — Diretriz do plano de reorganização. A adoção em código exige evidência. Permanecem válidas as [decisões do MVP](../../MVP/08-decisoes-vigentes.md).

## Contexto

Separar despacho pode expor uma rota sem política.

## Decisão e alternativa

Aplicar o contrato vigente em todo caminho de ferramenta e testar recusas sem efeitos. Confiar na aprovação isolada violaria a restrição de acesso a documentos e escrita.

## Consequência

Repetir a matriz ao incluir adaptador ou ferramenta.

**Referências na revisão inicial** — [AgentToolRegistry](../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/AgentToolRegistry.cs) · [AgentToolRegistryGateTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentToolRegistryGateTests.cs) · [AgentToolRegistryTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentToolRegistryTests.cs).
