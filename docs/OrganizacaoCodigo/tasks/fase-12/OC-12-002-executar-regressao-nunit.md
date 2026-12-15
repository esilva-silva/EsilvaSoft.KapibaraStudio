# OC-12-002 — Executar regressão NUnit

[Fase 12](../../09-Fases/fase-12.md) · [Índice](../README.md) · [kapibara-validate-task](../../skills/kapibara-validate-task/SKILL.md)

**Estado** Concluída · **Prioridade** P2 · **Risco** Médio

**Responsável** Sol · **Revisão** Astra

[Dupla específica desta ficha](../README.md#subagentes) · Verificar riscos, invariantes e compatibilidade do lote antes do aceite.

**Dependências** — [OC-12-001](../../tasks/fase-12/OC-12-001-reconciliar-grafo-final.md).

## Objetivo e ponto de partida

Restaurar, compilar, executar suítes e guardas manuais em Windows e Linux.

Na revisão inicial, [IAppUpdateStorage](../../../../src/Abstractions/EsilvaSoft.KapibaraStudio.Updates.Abstractions/IAppUpdateStorage.cs) está em `Application` (28 linhas no arquivo, 3 declarações de tipo). Outros projetos ou pastas com menções a conferir como consumidores — Infrastructure, Infrastructure.System, UnitTests. A prova de referência é [AppUpdateStorageContractTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AppUpdateStorageContractTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../07-Qualidade/criterios-de-aceite.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Reunir resultados dos lotes e identificar a revisão exata a validar. Executar a seleção focada como complemento à matriz da fase.
2. Conferir resultados por suíte e rodar separadamente as duas guardas manuais do checklist.
3. Registrar por ambiente quais critérios foram demonstrados e quais continuam abertos. Separar automação e homologação manual. Não alterar versões do MVP.
4. Verificar as provas por critério e registrar o que falta sem editar o produto nessa etapa.

## Prova e aceite

- [x] Resultados por projeto e plataforma distinguem executados, ignorados, explícitos e bloqueios.
- [x] Parecer por critério e estado justificado sem promover fase do MVP.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "FullyQualifiedName~AppUpdateStorageContractTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Interromper publicação. Guardar o estado recuperável e testar a versão anterior em cópia compatível antes de reverter adaptadores. Não rebaixar esquema em uso.

**Evidências e pendências** — [Regressão NUnit em Windows e Ubuntu](../../evidencias/oc-12-002-regressao-windows-linux.md). A matriz final manteve todo o inventário de casos sintéticos. Testes reais e homologação nativa têm recortes próprios.
