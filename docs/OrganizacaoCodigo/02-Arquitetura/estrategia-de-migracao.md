# Migração em lotes reversíveis

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-01-007](../tasks/fase-01/OC-01-007-registrar-estrategia-de-compatibilidade.md) · [OC-03-006](../tasks/fase-03/OC-03-006-validar-piloto.md) · [OC-12-004](../tasks/fase-12/OC-12-004-ensaiar-recuperacao-e-reversao.md)

Fixar revisão e consumidores. Executar caracterização. Extrair tipos e referências mínimas em conjunto compilável. Migrar clientes e testar as duas raízes de composição. Medir o resultado antes de remover caminhos antigos. Uma troca de assembly pode quebrar consumidores binários mesmo mantendo o namespace.

Reverter o lote de fontes e locks de forma coordenada. Se houver consumidor externo preservado, verificar encaminhamento de tipos e compatibilidade em teste antes de publicar. Ensaiar retorno com cópias, respeitar migração aditiva e impedir gravação sobre estado desconhecido. Ver [modelo de classe](../templates/migracao-classe.md).

**Referências na revisão inicial** — [AppVersion](../../../src/EsilvaSoft.KapibaraStudio.Core/AppVersion.cs) · [AppUpdateSelectorTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AppUpdateSelectorTests.cs) · [IAppUpdateService](../../../src/EsilvaSoft.KapibaraStudio.Application/IAppUpdateService.cs) · [AppUpdateUiTests](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/AppUpdateUiTests.cs) · [IWorkspaceSessionRepository](../../../src/Abstractions/EsilvaSoft.KapibaraStudio.Workspace.Abstractions/IWorkspaceSessionRepository.cs) · [WorkspaceStorageContractTests](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/WorkspaceStorageContractTests.cs).
