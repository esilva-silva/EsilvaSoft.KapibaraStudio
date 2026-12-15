# ADR-OC-003 — Um tipo por arquivo

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-01-005](../tasks/fase-01/OC-01-005-definir-convencoes-de-tipos.md) · [OC-05-010](../tasks/fase-05/OC-05-010-concluir-varredura-de-tipos.md)

**Estado** — Diretriz do plano de reorganização. A adoção em código exige evidência. Permanecem válidas as [decisões do MVP](../../MVP/08-decisoes-vigentes.md).

## Contexto

Partes e tipos privados escondem alcance do estado.

## Decisão e alternativa

Extrair tipos manuais para arquivos próprios. Manter uma declaração manual `partial` quando a geração exigir. Em 14/12/2026, o responsável pelo produto aprovou preservar oito nomes públicos aninhados. O nome CLR inclui o tipo que os contém. Movê-los para o nível superior quebraria referências de consumidores já compilados.

| Projeto | Tipos públicos com identidade preservada |
| --- | --- |
| Application | `AgentBrokerProtocol+ErrorCodes` e `AgentBrokerProtocol+MessageTypes` |
| Autocomplete.Core | `EditorRequestScope+RequestLease` |
| Desktop | `App+ClaudeCodeAccountHandler`, `App+CodexAccountHandler` e `App+CopilotAccountHandler` |
| Desktop | `MainWindowViewModel+ImportCheckpointChoice` e `MainWindowViewModel+ProfilerCaptureChoice` |

## Consequência

A guarda deve exigir exatamente uma declaração aninhada de cada nome aprovado no projeto indicado e verificar a visibilidade pública no assembly compilado. Cada exceção acompanha o tipo proprietário quando ele muda de arquivo. Novos aninhamentos continuam sujeitos à guarda. Revisar visibilidade e conflitos de nomes a cada extração. [Lista de nomes CLR](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/Fixtures/source-type-layout-public-compatibility.tsv) · [Guarda NUnit](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/UnitSystemBoundaryIntegrationTestsTypeLayout.cs)

**Referências na revisão inicial** — [ApplicationLanguages](../../../src/EsilvaSoft.KapibaraStudio.Core/ApplicationLanguages.cs) · [ApplicationLanguageTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/ApplicationLanguageTests.cs) · [IAppUpdateStorage](../../../src/Abstractions/EsilvaSoft.KapibaraStudio.Updates.Abstractions/IAppUpdateStorage.cs) · [UnitSystemBoundaryIntegrationTests](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/UnitSystemBoundaryIntegrationTests.cs).
