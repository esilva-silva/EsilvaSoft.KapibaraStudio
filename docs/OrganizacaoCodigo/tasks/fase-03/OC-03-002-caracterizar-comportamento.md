# OC-03-002 — Caracterizar comportamento

[Fase 03](../../09-Fases/fase-03.md) · [Índice](../README.md) · [kapibara-write-nunit](../../skills/kapibara-write-nunit/SKILL.md)

**Estado** Concluída · **Prioridade** P1 · **Risco** Alto

**Responsável** Sol · **Revisão** Astra

[Dupla da skill](../README.md#subagentes) · Verificar riscos, invariantes e compatibilidade do lote antes do aceite.

**Dependências** — [OC-03-001](../../tasks/fase-03/OC-03-001-mapear-contratos.md).

## Objetivo e ponto de partida

Exercitar hash incorreto, timeout, cancelamento, concorrência e pacote gerenciado com HTTP falso.

Na revisão inicial, [GitHubAppUpdateService](../../../../src/EsilvaSoft.KapibaraStudio.Infrastructure/GitHubAppUpdateService.cs) está em `Infrastructure` (158 linhas no arquivo, 3 declarações de tipo). Outros projetos ou pastas com menções a conferir como consumidores — Desktop, IntegrationTests, UnitTests. A prova de referência é [AppUpdateStorageContractTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AppUpdateStorageContractTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../05-Testes/estrategia-nunit.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de GitHubAppUpdateService antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Simular a sequência de abertura, escrita, fechamento, verificação e publicação com um registro de eventos.
3. Acrescentar somente caracterizações faltantes sem alterar o serviço. Preservar IAppUpdateService e ApplicationOperationScope em Application.
4. Compare descoberta antes e depois. Use HTTP falso e preserve Explicit e LocalModelIntegration nos casos reais. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] Só pacote verificado e fechado chega ao commit e descarte preserva outra transação.
- [x] Cenários, filtro, quantidade executada e regressão capturada.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "FullyQualifiedName~AppUpdateStorageContractTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter em conjunto referências, arquivos movidos, solução e locks do lote. Recompilar todos os clientes e verificar identidades de tipos.

**Evidências e pendências** — Sol acrescentou a caracterização, Astra revisou e o chat principal confirmou 15 aprovações, duas falhas esperadas no controle e a guarda de tipos. [Evidência](../../evidencias/oc-03-002-2026-12-14-2f00200.md).
