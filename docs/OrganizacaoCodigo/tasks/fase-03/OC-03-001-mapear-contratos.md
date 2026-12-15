# OC-03-001 — Mapear contratos

[Fase 03](../../09-Fases/fase-03.md) · [Índice](../README.md) · [kapibara-extract-abstractions](../../skills/kapibara-extract-abstractions/SKILL.md)

**Estado** Concluída · **Prioridade** P1 · **Risco** Alto

**Responsável** Astra · **Revisão** Sol

[Dupla específica desta ficha](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-02-008](../../tasks/fase-02/OC-02-008-proteger-localizacao-dinamica.md).

## Objetivo e ponto de partida

Fechar assinaturas de IAppUpdateStorage e IAppUpdateStaging com AppUpdateInstallation, AppUpdateAvailability e StagedAppUpdate.

Na revisão inicial, [IAppUpdateStorage](../../../../src/Abstractions/EsilvaSoft.KapibaraStudio.Updates.Abstractions/IAppUpdateStorage.cs) está em `Application` (28 linhas no arquivo, 3 declarações de tipo). Outros projetos ou pastas com menções a conferir como consumidores — Infrastructure, Infrastructure.System, UnitTests. A prova de referência é [AppUpdateStorageContractTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AppUpdateStorageContractTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../02-Arquitetura/abstractions-e-contratos.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Conferir fontes e testes na mesma revisão e anotar divergências com o diagnóstico inicial.
2. Rastrear os tipos das propriedades e parâmetros até Core ou BCL e marcar o escopo concreto fora do piloto.
3. Comparar o que IAppUpdateStorage oferece ao consumidor com os cenários de AppUpdateStorageContractTests. Anotar a lacuna relevante para o critério de aceite.
4. Registrar a proposta, símbolos afetados e limitações da análise. Este levantamento não altera fontes ou projetos.

## Prova e aceite

- [x] Cinco tipos mapeados com AppVersion, LinuxPackageManager e AppUpdateRelease em Core.
- [x] Registro vinculado à revisão com localização do símbolo e da prova de referência.
- [x] Fontes e limitações registradas sem alterar o produto.

Comando de inspeção. A seleção vazia não comprova o critério.

```powershell
git grep -n -w IAppUpdateStorage -- src tests tools
node scripts/check-docs-reader.cjs
```

**Reversão** — Retificar o levantamento mantendo a identificação da revisão anterior. Não editar fontes.

**Evidências e pendências** — Astra mapeou os cinco tipos e Sol conferiu assinaturas, fechamento em Core, DI e persistência. Os 12 casos de referência passaram. [Evidência](../../evidencias/oc-03-001-2026-12-14-2f00200.md).
