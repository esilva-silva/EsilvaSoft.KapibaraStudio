# OC-03-005 — Atualizar consumidores

[Fase 03](../../09-Fases/fase-03.md) · [Índice](../README.md) · [kapibara-organize-projects](../../skills/kapibara-organize-projects/SKILL.md)

**Estado** Pendente · **Prioridade** P1 · **Risco** Alto

**Responsável** Sol · **Revisão** Astra

[Dupla da skill](../README.md#subagentes) · Verificar riscos, invariantes e compatibilidade do lote antes do aceite.

**Dependências** — [OC-03-004](../../tasks/fase-03/OC-03-004-extrair-tipos.md).

## Objetivo e ponto de partida

Revisar Application, Infrastructure, Infrastructure.System, Desktop e testes incluindo registro DI.

Na revisão inicial, [LocalAppUpdateStorage](../../../../src/EsilvaSoft.KapibaraStudio.Infrastructure.System/LocalAppUpdateStorage.cs) está em `Infrastructure.System` (134 linhas no arquivo, 2 declarações de tipo). Outros projetos ou pastas com menções a conferir como consumidores — Infrastructure, IntegrationTests. A prova de referência é [AppUpdateServiceTests](../../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/AppUpdateServiceTests.cs) em `IntegrationTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../02-Arquitetura/regras-de-dependencia.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de LocalAppUpdateStorage antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Inspecionar a resolução efetiva em ServiceCollectionExtensions e manter a mesma vida do adaptador.
3. Implementar somente a mudança delimitada pelo objetivo e conferir o impacto nos consumidores. Preservar IAppUpdateService e ApplicationOperationScope em Application. Não instalar atualizações.
4. Atualize apenas projetos afetados, regenere locks necessários e repita restore travado nas variantes disponíveis. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [ ] Resolução usa armazenamento original e aplicação gerenciada não prepara pacote.
- [ ] Grafo antes e depois e justificativa por arquivo de lock.
- [ ] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. Integração manual fora do CI. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.IntegrationTests/EsilvaSoft.KapibaraStudio.IntegrationTests.csproj --no-build --no-restore --filter "FullyQualifiedName~AppUpdateServiceTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter em conjunto referências, arquivos movidos, solução e locks do lote. Recompilar todos os clientes e verificar identidades de tipos.

**Evidências e pendências** — Sem execução registrada. Preencher o [modelo](../../templates/evidencia.md) com revisão, ambiente, resultado, lacuna e próximo passo. Aplicar o [checklist comum](../../CHECKLIST.md).
