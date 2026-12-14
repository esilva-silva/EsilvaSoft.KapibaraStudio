# Custos de operação em grandes volumes

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-11-004](../tasks/fase-11/OC-11-004-medir-custo-de-grandes-volumes.md)

Usar exportação em fluxo com massas sintéticas de tamanhos crescentes e mesmo armazenamento. Fixar build, hardware, sistema e backend. Registrar aquecimento, repetições, mediana, dispersão, pico de memória e alocações, distinguindo custo de I/O. Comparar também cancelamento e descarte.

Se o pico passar a acompanhar o tamanho inteiro do arquivo, investigar materialização desnecessária. Manter limites de segurança na medição. Benchmarks e medições são manuais, fora de CI e release. Testes das ferramentas exigem EnableBenchmarkTests=true localmente.

**Referências na revisão inicial** — [MongoDatabaseExportImportService](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure/MongoDatabaseExportImportService.cs) · [MongoDatabaseExportImportTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/MongoDatabaseExportImportTests.cs).
