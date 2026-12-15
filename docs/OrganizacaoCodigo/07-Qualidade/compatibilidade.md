# Compatibilidade de fonte, binário e dados

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-01-007](../tasks/fase-01/OC-01-007-registrar-estrategia-de-compatibilidade.md) · [OC-12-004](../tasks/fase-12/OC-12-004-ensaiar-recuperacao-e-reversao.md)

Compare namespaces, nomes públicos, parâmetros opcionais, valores numéricos de enums, bindings e nulabilidade. A mudança de assembly exige verificar reflexão e clientes compilados. Recompilar a solução não prova compatibilidade com binários externos.

Reabrir cópia de sessão anterior, conferir UUIDs e preferências, simular arquivo ilegível e caminhos sensíveis a caixa. Validar Windows e Linux e variantes nativas pertinentes. Se a versão antiga não entender o formato, documentar restauração segura, sem downgrade destrutivo.

Antes do retorno a um binário anterior, encerre o proprietário do LiteDB e preserve uma cópia fria. Compare em memória a projeção que o binário anterior gravaria com os campos da sessão preservada. `SchemaLearningDisabled` é uma preferência aditiva em v2. O binário anterior pode aceitar a leitura da sessão v2 e omitir a preferência ao gravar. O ensaio de reversão recusou esse retorno na verificação operacional, antes de gravar na cópia testada.

**Referências na revisão inicial** — [AppVersion](../../../src/EsilvaSoft.KapibaraStudio.Core/AppVersion.cs) · [AppUpdateSelectorTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AppUpdateSelectorTests.cs) · [IWorkspaceSessionRepository](../../../src/Abstractions/EsilvaSoft.KapibaraStudio.Workspace.Abstractions/IWorkspaceSessionRepository.cs) · [WorkspaceStorageContractTests](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/WorkspaceStorageContractTests.cs).
