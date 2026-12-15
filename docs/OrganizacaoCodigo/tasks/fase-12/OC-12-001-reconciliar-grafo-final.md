# OC-12-001 — Reconciliar grafo final

[Fase 12](../../09-Fases/fase-12.md) · [Índice](../README.md) · [kapibara-test-architecture](../../skills/kapibara-test-architecture/SKILL.md)

**Estado** Concluída · **Prioridade** P1 · **Risco** Médio

**Responsável** Astra · **Revisão** Sol

[Dupla específica desta ficha](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-11-006](../../tasks/fase-11/OC-11-006-revisar-metricas-e-duplicacoes.md).

## Objetivo e ponto de partida

Recontar dependências diretas e transitivas e rodar guardas por contexto.

Na revisão inicial, [IAutocompleteService](../../../../src/EsilvaSoft.KapibaraStudio.Application/IAutocompleteService.cs) está em `Application` (50 linhas no arquivo, 2 declarações de tipo). Outros projetos ou pastas com menções a conferir como consumidores — Desktop, Infrastructure, IntegrationTests, KapiLab, KapiLab.Tests, TestSupport, UnitTests. A prova de referência é [AutocompleteArchitectureTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AutocompleteArchitectureTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../05-Testes/testes-de-arquitetura.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Reunir resultados dos lotes e identificar a revisão exata a validar. Executar a seleção focada como complemento à matriz da fase.
2. Comparar o grafo pós-migração com a lista de arestas permitidas e fechar a contagem de tipos por arquivo.
3. Registrar por ambiente quais critérios foram demonstrados e quais continuam abertos. Separar automação e homologação manual. Não alterar versões do MVP.
4. Verificar as provas por critério e registrar o que falta sem editar o produto nessa etapa.

## Prova e aceite

- [x] Sem ciclos, SDK em contrato ou divisão manual pendente sem registro.
- [x] Regra, exceções delimitadas e prova de detecção.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "FullyQualifiedName~AutocompleteArchitectureTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Interromper publicação. Guardar o estado recuperável e testar a versão anterior em cópia compatível antes de reverter adaptadores. Não rebaixar esquema em uso.

**Evidências e pendências** — [Grafo final e fronteiras de contratos](../../evidencias/oc-12-001-grafo-final.md). A contagem de arestas reúne as declarações condicionais. A regressão Release por plataforma segue na OC-12-002.
