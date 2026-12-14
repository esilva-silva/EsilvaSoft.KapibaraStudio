# OC-04-006 — Delimitar portas MongoDB

[Fase 04](../../09-Fases/fase-04.md) · [Índice](../README.md) · [kapibara-design-context](../../skills/kapibara-design-context/SKILL.md)

**Estado** Pendente · **Prioridade** P2 · **Risco** Médio

**Responsável** Astra · **Revisão** Sol

[Dupla da skill](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-04-001](../../tasks/fase-04/OC-04-001-isolar-operacoes-acompanhadas.md).

## Objetivo e ponto de partida

Agrupar consultas e mutações por consumidor em MongoDB.Abstractions, isolando tipos do driver.

Na revisão inicial, [IMongoWorkspaceService](../../../../src/EsilvaSoft.KapibaraStudio.Application/IMongoWorkspaceService.cs) está em `Application` (114 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — Infrastructure, IntegrationTests, KapiLab, TestSupport, UnitTests. A prova de referência é [MongoWorkspaceMutationValidationTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/MongoWorkspaceMutationValidationTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../02-Arquitetura/contextos-e-responsabilidades.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de IMongoWorkspaceService antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Inventariar os métodos consumidos pelo Explorer separadamente daqueles que autorizam efeitos no banco.
3. Implementar somente a mudança delimitada pelo objetivo e conferir o impacto nos consumidores. Demonstrar consumidor e ausência de ciclos antes de criar projeto.
4. Compare com o Core existente. Evite criar assembly para uma dependência privada. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [ ] Contratos preservam BSON e validação de destino sem expor cliente concreto.
- [ ] Mapa de entradas, saídas, consumidores, riscos e destino por tipo.
- [ ] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "FullyQualifiedName~MongoWorkspaceMutationValidationTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter em conjunto referências, arquivos movidos, solução e locks do lote. Recompilar todos os clientes e verificar identidades de tipos.

**Evidências e pendências** — Sem execução registrada. Preencher o [modelo](../../templates/evidencia.md) com revisão, ambiente, resultado, lacuna e próximo passo. Aplicar o [checklist comum](../../CHECKLIST.md).
