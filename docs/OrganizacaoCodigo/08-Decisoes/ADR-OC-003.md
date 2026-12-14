# ADR-OC-003 — Um tipo por arquivo

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-01-005](../tasks/fase-01/OC-01-005-definir-convencoes-de-tipos.md) · [OC-05-010](../tasks/fase-05/OC-05-010-concluir-varredura-de-tipos.md)

**Estado** — Diretriz do plano de reorganização. A adoção em código exige evidência. Permanecem válidas as [decisões do MVP](../../MVP/08-decisoes-vigentes.md).

## Contexto

Partes e tipos privados escondem alcance do estado.

## Decisão e alternativa

Extrair todos os tipos manuais e manter somente partial exigido por geração. Agrupar auxiliares reduziria arquivos mas manteria a exceção que a guarda precisa eliminar.

## Consequência

Revisar visibilidade e conflitos de nomes a cada extração.

**Referências na revisão inicial** — [ApplicationLanguages](../../../src/EsilvaSoft.KapibaraStudio.Core/ApplicationLanguage.cs) · [ApplicationLanguageTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/ApplicationLanguageTests.cs) · [IAppUpdateStorage](../../../src/EsilvaSoft.KapibaraStudio.Application/IAppUpdateStorage.cs) · [UnitSystemBoundaryIntegrationTests](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/UnitSystemBoundaryIntegrationTests.cs).
