# Um tipo manual por arquivo

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-01-005](../tasks/fase-01/OC-01-005-definir-convencoes-de-tipos.md) · [OC-05-001](../tasks/fase-05/OC-05-001-separar-tipos-do-dominio.md) · [OC-05-010](../tasks/fase-05/OC-05-010-concluir-varredura-de-tipos.md)

Nomear o arquivo pelo tipo declarado, incluindo class, record, struct, interface, enum e delegate. Separar ApplicationLanguage.cs de ApplicationLanguages.cs. Extrair auxiliares aninhados para arquivos próprios com acesso `internal`, dependências mínimas e nomes contextuais. Preservar as oito identidades aninhadas aprovadas. [ADR-OC-003](../08-Decisoes/ADR-OC-003.md)

Quando tipos de mesmo nome diferirem pela aridade genérica, use os parâmetros para distinguir os nomes dos arquivos. Por exemplo, `AgentPersistenceResult.cs` contém a fábrica e `AgentPersistenceResultOfT.cs` contém `AgentPersistenceResult<T>`. Os nomes dos tipos conservam a identidade original.

Extrair de parciais manuais um colaborador por responsabilidade. Conservar uma única declaração manual partial quando exigida por Avalonia, MVVM, serialização ou outro gerador identificado. Preservar a convenção .axaml.cs. Aplicar a testes, ferramentas e experimentos mantidos. Arquivos só de atributos ou instruções não precisam de tipos artificiais.

**Referências na revisão inicial** — [ApplicationLanguages](../../../src/EsilvaSoft.KapibaraStudio.Core/ApplicationLanguages.cs) · [ApplicationLanguageTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/ApplicationLanguageTests.cs) · [ApplicationLanguage](../../../src/EsilvaSoft.KapibaraStudio.Core/ApplicationLanguage.cs) · [IAppUpdateStorage](../../../src/Abstractions/EsilvaSoft.KapibaraStudio.Updates.Abstractions/IAppUpdateStorage.cs) · [UnitSystemBoundaryIntegrationTests](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/UnitSystemBoundaryIntegrationTests.cs).
