# Destino, aprovação e auditoria

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-02-005](../tasks/fase-02/OC-02-005-proteger-identidade-bson.md) · [OC-07-007](../tasks/fase-07/OC-07-007-revisar-mutacoes-e-indices.md) · [OC-08-002](../tasks/fase-08/OC-08-002-isolar-navegacao-do-explorer.md)

Manter seleção do Explorer independente do contexto de cada aba. Conferir autorização, destino e pré-condições antes de mutação humana. Confirmar a operação efetiva e registrar o resultado sanitizado. Preservar Extended JSON e representação UUID em todo o percurso.

Separar prévia de execução. Se o destino mudar, recusar o reaproveitamento de confirmação. Em cancelamento após envio, comunicar o estado conhecido e orientar conferência do resultado. Não repetir escrita automaticamente.

**Referências na revisão inicial** — [IdentifierRepresentationService](../../../src/EsilvaSoft.KapibaraStudio.Core/IdentifierRepresentationService.cs) · [UuidCodecTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/UuidCodecTests.cs) · [MongoWorkspaceService](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure/MongoWorkspaceService.cs) · [MongoWorkspaceMutationValidationTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/MongoWorkspaceMutationValidationTests.cs) · [ExplorerNodeViewModel](../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/ExplorerNodeViewModel.cs) · [DatabaseExplorerUiTests](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/DatabaseExplorerUiTests.cs).
