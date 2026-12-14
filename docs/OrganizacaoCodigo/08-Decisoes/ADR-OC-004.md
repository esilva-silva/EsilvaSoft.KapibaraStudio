# ADR-OC-004 — Propriedade do banco

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-05-007](../tasks/fase-05/OC-05-007-recompor-parciais-de-persistencia.md) · [OC-07-001](../tasks/fase-07/OC-07-001-isolar-banco-local.md)

**Estado** — Diretriz do plano de reorganização. A adoção em código exige evidência. Permanecem válidas as [decisões do MVP](../../MVP/08-decisoes-vigentes.md).

## Contexto

Vinte e três partes compartilham o acesso a dados.

## Decisão e alternativa

Delegar a repositórios sob um proprietário LiteDB em DI. Abrir conexão por repositório viola a exclusividade e fragmenta o encerramento.

## Consequência

Testar falha, reabertura e descarte em cada divisão.

**Referências na revisão inicial** — [LiteDbConnectionProfileRepository](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure.System/LiteDbConnectionProfileRepository.cs) · [LiteDbTeardownDiagnosticsTests](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/LiteDbTeardownDiagnosticsTests.cs) · [LiteDbConnectionProfileRepositoryTests](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/LiteDbConnectionProfileRepositoryTests.cs).
