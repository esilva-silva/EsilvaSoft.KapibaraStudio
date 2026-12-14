# Diagnóstico sanitizado

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-00-007](../tasks/fase-00/OC-00-007-mapear-dados-sensiveis.md) · [OC-11-001](../tasks/fase-11/OC-11-001-auditar-privacidade-ponta-a-ponta.md)

Registrar operação, identificador opaco de correlação, código estável, duração e estado terminal. Usar lista positiva de campos. Excluir URI completa, credenciais, prompts, scripts, documentos e corpo bruto de exceções externas.

Injetar uma marca fictícia no valor da entrada e em uma exceção interna. Buscar a marca nos destinos de teste, inclusive auditoria, sem imprimir seu conteúdo. Manter dados suficientes para identificar a fase da falha sem revelar a entrada.

**Referências na revisão inicial** — [IConnectionSecretStore](../../../src/EsilvaSoft.KapibaraStudio.Application/IConnectionSecretStore.cs) · [SecretStoreContractsTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/SecretStoreContractsTests.cs) · [IAgentContextProvider](../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/IAgentContextProvider.cs) · [AgentContextProviderRedactionTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentContextProviderRedactionTests.cs).
