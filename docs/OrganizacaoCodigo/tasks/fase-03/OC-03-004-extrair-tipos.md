# OC-03-004 — Extrair tipos

[Fase 03](../../09-Fases/fase-03.md) · [Índice](../README.md) · [kapibara-extract-abstractions](../../skills/kapibara-extract-abstractions/SKILL.md)

**Estado** Concluída · **Prioridade** P1 · **Risco** Alto

**Responsável** Sol · **Revisão** Astra

[Dupla da skill](../README.md#subagentes) · Verificar riscos, invariantes e compatibilidade do lote antes do aceite.

**Dependências** — [OC-03-003](../../tasks/fase-03/OC-03-003-criar-projeto-abstractions.md).

## Objetivo e ponto de partida

Mover os cinco tipos em arquivos individuais mantendo namespace inicial e referências necessárias para compilar.

Na revisão inicial, [IAppUpdateStaging](../../../../src/Abstractions/EsilvaSoft.KapibaraStudio.Updates.Abstractions/IAppUpdateStaging.cs) está em `Application` (28 linhas no arquivo, 3 declarações de tipo). Outros projetos ou pastas com menções a conferir como consumidores — Infrastructure, Infrastructure.System, UnitTests. A prova de referência é [AppUpdateStorageContractTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AppUpdateStorageContractTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../02-Arquitetura/abstractions-e-contratos.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de IAppUpdateStaging antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Comparar cada assinatura com a lista de OC-03-001 e preservar a ordem dos argumentos e os valores dos enums.
3. Extrair IAppUpdateStorage, IAppUpdateStaging, AppUpdateInstallation, AppUpdateAvailability e StagedAppUpdate em Updates.Abstractions. Preservar IAppUpdateService e ApplicationOperationScope em Application.
4. Mova o conjunto mínimo preservando nomes e identidade persistida. Compile consumidores e confira o registro DI. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] Uma definição por tipo, mesma nulabilidade, valores de enum e IDisposable.
- [x] Diff da API pública, consumidores recompilados e testes de contrato.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "FullyQualifiedName~AppUpdateStorageContractTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter em conjunto referências, arquivos movidos, solução e locks do lote. Recompilar todos os clientes e verificar identidades de tipos.

**Evidências e pendências** — Sol moveu os cinco tipos, Astra confirmou a API e o chat principal comprovou os encaminhamentos com o cliente compilado antes da extração. Os restores e a exceção preexistente de BrandAssets estão registrados. [Evidência](../../evidencias/oc-03-004-2026-12-14-2f00200.md).
