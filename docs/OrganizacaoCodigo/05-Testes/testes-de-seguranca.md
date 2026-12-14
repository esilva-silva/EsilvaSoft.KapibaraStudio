# Provar a ausência de efeitos indevidos

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-02-004](../tasks/fase-02/OC-02-004-proteger-autorizacao-das-ferramentas.md) · [OC-11-001](../tasks/fase-11/OC-11-001-auditar-privacidade-ponta-a-ponta.md) · [OC-11-002](../tasks/fase-11/OC-11-002-revisar-arquivos-e-processos.md)

Em recusa de autorização observar simultaneamente erro de domínio e zero despachos ao adaptador proibido. Em arquivos usar diretório temporário, confirmar o conteúdo e ocupar o destino antes da criação. Conferir que o arquivo prévio permanece idêntico.

Usar marcadores fictícios independentes para credencial, documento e script. Verificar ausência em logs e snapshots e presença apenas no destino autorizado. Não registrar o conteúdo do campo ao reportar divergência.

**Referências na revisão inicial** — [AgentToolRegistry](../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/AgentToolRegistry.cs) · [AgentToolRegistryGateTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentToolRegistryGateTests.cs) · [IAgentContextProvider](../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/IAgentContextProvider.cs) · [AgentContextProviderRedactionTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentContextProviderRedactionTests.cs) · [IAgentWorkspaceFileCreator](../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/IAgentWorkspaceFileCreator.cs) · [AgentWorkspaceFileCreationIntegrationTests](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/AgentWorkspaceFileCreationIntegrationTests.cs).
