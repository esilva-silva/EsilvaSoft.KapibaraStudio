# OC-04-001 — Isolar operações acompanhadas

[Fase 04](../../09-Fases/fase-04.md) · [Índice](../README.md) · [kapibara-extract-abstractions](../../skills/kapibara-extract-abstractions/SKILL.md)

**Estado** Pendente · **Prioridade** P1 · **Risco** Médio

**Responsável** Astra · **Revisão** Sol

[Dupla específica desta ficha](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-03-006](../../tasks/fase-03/OC-03-006-validar-piloto.md).

## Objetivo e ponto de partida

Definir em Operations.Abstractions a porta mínima de progresso e token, adaptar o escopo e só então rever IAppUpdateService.

Na revisão inicial, [ApplicationOperationScope](../../../../src/EsilvaSoft.KapibaraStudio.Application/ApplicationOperationScope.cs) está em `Application` (73 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — Infrastructure, IntegrationTests. A prova de referência é [WorkspaceBehaviorTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/WorkspaceBehaviorTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../02-Arquitetura/abstractions-e-contratos.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de ApplicationOperationScope antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Identificar o subconjunto de Token e Report usado no download e deixar o descarte com quem iniciou a operação.
3. Implementar somente a mudança delimitada pelo objetivo e conferir o impacto nos consumidores. Demonstrar consumidor e ausência de ciclos antes de criar projeto.
4. Mova o conjunto mínimo preservando nomes e identidade persistida. Compile consumidores e confira o registro DI. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [ ] Progresso, cancelamento e descarte continuam com o dono original sem expor ApplicationOperationService.
- [ ] Diff da API pública, consumidores recompilados e testes de contrato.
- [ ] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "FullyQualifiedName~WorkspaceBehaviorTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter em conjunto referências, arquivos movidos, solução e locks do lote. Recompilar todos os clientes e verificar identidades de tipos.

**Evidências e pendências** — Sem execução registrada. Preencher o [modelo](../../templates/evidencia.md) com revisão, ambiente, resultado, lacuna e próximo passo. Aplicar o [checklist comum](../../CHECKLIST.md).
