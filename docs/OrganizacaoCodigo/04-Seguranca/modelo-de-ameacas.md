# Revisão por fronteira de confiança

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-00-007](../tasks/fase-00/OC-00-007-mapear-dados-sensiveis.md) · [OC-01-006](../tasks/fase-01/OC-01-006-definir-fronteiras-de-seguranca.md)

Para cada entrada externa identificar ator, ativo, permissão, destino, efeito e sinal de falha. Separar comandos humanos, ferramentas, processos de provider e arquivos locais. Um resultado humano capturado continua sujeito a consentimento e escopo.

Partir da [matriz de riscos](../01-Diagnostico/riscos-seguranca.md). Usar dados sintéticos, registrar recusa esperada e observar que o adaptador não foi chamado. Reavaliar quando mudar o responsável pela autorização ou a persistência. Usar a [ficha de revisão](../templates/revisao-seguranca.md).

**Referências na revisão inicial** — [IConnectionSecretStore](../../../src/EsilvaSoft.KapibaraStudio.Application/IConnectionSecretStore.cs) · [SecretStoreContractsTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/SecretStoreContractsTests.cs) · [IAgentPermissionEvaluator](../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/IAgentPermissionEvaluator.cs) · [AgentPermissionEvaluatorTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentPermissionEvaluatorTests.cs).
