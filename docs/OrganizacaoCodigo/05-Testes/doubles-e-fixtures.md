# Doubles determinísticos

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-05-006](../tasks/fase-05/OC-05-006-separar-doubles-de-testes.md) · [OC-10-003](../tasks/fase-10/OC-10-003-decompor-gestao-de-modelos.md)

Um double por arquivo com visibilidade interna e nome do contexto. Manter estado por caso. Compartilhar via TestSupport apenas quando a mesma semântica for consumida em projetos diferentes. Controlar interleavings por sinais e assegurar liberação dos sinais na limpeza.

Simular HTTP com HttpMessageHandler falso. Para runtime local simular aquisição, geração, falha e devolução. Registrar ordem de eventos relevantes sem depender de tempo de parede, rede, pesos ou credenciais.

**Referências na revisão inicial** — [AppUpdateStorageContractTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AppUpdateStorageContractTests.cs) · [LocalAiModelService](../../../src/EsilvaSoft.KapibaraStudio.Application/LocalAiModelService.cs) · [LocalAiModelServiceTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/LocalAiModelServiceTests.cs).
