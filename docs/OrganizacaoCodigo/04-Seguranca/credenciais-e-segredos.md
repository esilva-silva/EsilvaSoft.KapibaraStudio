# Referências a credenciais

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-04-003](../tasks/fase-04/OC-04-003-separar-seguranca-e-segredos.md) · [OC-07-003](../tasks/fase-07/OC-07-003-isolar-gravacao-de-perfil.md)

O perfil mantém referência ao segredo quando aplicável. Não propagar valores a snapshots, logs ou mensagens. Simular indisponibilidade no armazenamento de plataforma e falha ao salvar perfil. Distinguir referência inexistente de erro de leitura.

Conservar os caminhos oficiais de autenticação. Para Claude Code excluir leitura de arquivos de credenciais, captura ou reuso de tokens, endpoints privados e fallback silencioso para Anthropic API. Ensaios com doubles não usam contas reais.

**Referências na revisão inicial** — [ISecretStore](../../../src/Abstractions/EsilvaSoft.KapibaraStudio.Security.Abstractions/ISecretStore.cs) · [SecretStoreContractsTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/SecretStoreContractsTests.cs) · [IConnectionSecretStore](../../../src/EsilvaSoft.KapibaraStudio.Application/IConnectionSecretStore.cs) · [SecureConnectionProfileSaveTests](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/SecureConnectionProfileSaveTests.cs).
