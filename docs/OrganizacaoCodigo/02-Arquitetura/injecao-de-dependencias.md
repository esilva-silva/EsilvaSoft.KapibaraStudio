# Registro e escopo de dependências

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-03-005](../tasks/fase-03/OC-03-005-atualizar-consumidores.md) · [OC-06-007](../tasks/fase-06/OC-06-007-revisar-composicao-de-servicos.md)

Usar construtor para dependências obrigatórias. Registrar portas nas extensões existentes e limitar resolução explícita ao ponto de composição. Não materializar outro contêiner durante os registros. Ao expor vários repositórios, injetar o proprietário LiteDB compartilhado sem transferir a cada um o dever de fechá-lo.

Confirmar em teste a identidade dos singletons e a independência de duas sessões. Rastrear quem cancela e descarta objetos de escopo curto. Detectar captura de recursos de aba em singletons e registro duplicado por interface.

**Referências na revisão inicial** — [LocalAppUpdateStorage](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure.System/LocalAppUpdateStorage.cs) · [AppUpdateServiceTests](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/AppUpdateServiceTests.cs) · [WorkspaceService](../../../src/EsilvaSoft.KapibaraStudio.Application/WorkspaceService.cs) · [DesktopAgentCompositionTests](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/DesktopAgentCompositionTests.cs).
