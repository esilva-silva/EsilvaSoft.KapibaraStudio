# Documentar contratos frágeis

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-03-001](../tasks/fase-03/OC-03-001-mapear-contratos.md) · [OC-01-007](../tasks/fase-01/OC-01-007-registrar-estrategia-de-compatibilidade.md)

Em IAppUpdateStaging documentar responsabilidade sobre o stream, verificação antes do commit e descarte sem commit. Em APIs assíncronas registrar sinais de cancelamento aceitos, efeitos já possíveis e destino do resultado.

Usar comentários para explicar invariantes e decisões locais. Evitar repetir a assinatura. Verificar referências XML, parâmetros, nulabilidade e exemplos contra testes. Atualizar contratos oficiais quando a futura implementação alterar comportamento.

**Referências na revisão inicial** — [IAppUpdateStorage](../../../src/Abstractions/EsilvaSoft.KapibaraStudio.Updates.Abstractions/IAppUpdateStorage.cs) · [AppUpdateStorageContractTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AppUpdateStorageContractTests.cs) · [AppVersion](../../../src/EsilvaSoft.KapibaraStudio.Core/AppVersion.cs) · [AppUpdateSelectorTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AppUpdateSelectorTests.cs).
