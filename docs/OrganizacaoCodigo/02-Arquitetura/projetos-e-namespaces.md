# Identidade de projeto e namespace

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-03-003](../tasks/fase-03/OC-03-003-criar-projeto-abstractions.md) · [OC-03-005](../tasks/fase-03/OC-03-005-atualizar-consumidores.md)

Usar a pasta src/Abstractions/EsilvaSoft.KapibaraStudio.Updates.Abstractions/ com EsilvaSoft.KapibaraStudio.Updates.Abstractions.csproj. Substituir Updates pelo nome da [matriz](contextos-e-responsabilidades.md). Implementações ficam em src/EsilvaSoft.KapibaraStudio.<Contexto>/ ou em projeto especializado existente.

Registrar o projeto na solução e herdar framework, nullable e versões centrais. Para tipos novos usar namespace do assembly e subdomínio. No piloto manter o namespace de origem, revisar reflexão, XML e nomes qualificados. Separar renomeação posterior da troca de assembly.

**Referências na revisão inicial** — [AppUpdateAvailability](../../../src/Abstractions/EsilvaSoft.KapibaraStudio.Updates.Abstractions/AppUpdateAvailability.cs) · [AppSystemBoundaryTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AppSystemBoundaryTests.cs) · [LocalAppUpdateStorage](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure.System/LocalAppUpdateStorage.cs) · [AppUpdateServiceTests](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/AppUpdateServiceTests.cs).
