# OC-10-005 — Separar autocomplete determinístico

[Fase 10](../../09-Fases/fase-10.md) · [Índice](../README.md) · [kapibara-design-context](../../skills/kapibara-design-context/SKILL.md)

**Estado** Concluída · **Prioridade** P1 · **Risco** Alto

**Responsável** Sol · **Revisão** Astra

[Dupla específica desta ficha](../README.md#subagentes) · Verificar riscos, invariantes e compatibilidade do lote antes do aceite.

**Dependências** — [OC-10-001](../../tasks/fase-10/OC-10-001-separar-catalogo-de-ferramentas.md).

## Objetivo e ponto de partida

Testar sugestões sem modelo e fronteira entre contexto do editor e opção explícita de IA.

Na revisão inicial, [MqlAutocompleteService](../../../../src/EsilvaSoft.KapibaraStudio.Application/MqlAutocompleteService.cs) está em `Application` (16 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — Benchmarks, Desktop, UnitTests. A prova de referência é [MqlAutocompleteServiceTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/MqlAutocompleteServiceTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../02-Arquitetura/contextos-e-responsabilidades.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de MqlAutocompleteService antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Desconectar o double de IA e verificar que a ordenação tradicional independe de pesos ou rede.
3. Implementar somente a mudança delimitada pelo objetivo e conferir o impacto nos consumidores. Manter autenticação oficial. Tools jamais consultam documentos ou escrevem no MongoDB. Sem modelos reais em CI.
4. Compare com o Core existente. Evite criar assembly para uma dependência privada. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] Fluxo tradicional continua offline e não dispara geração por conta própria.
- [x] Mapa de entradas, saídas, consumidores, riscos e destino por tipo.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "FullyQualifiedName~MqlAutocompleteServiceTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter apenas a unidade alterada e seus chamadores. Repetir a caracterização mantendo fixtures válidas, formatos e proteções existentes.

**Evidências e pendências** — Passaram 39 unitários nas duas execuções, 13 provas de ranking e três testes Headless do editor. A fronteira existente atende ao autocomplete tradicional e à preferência explícita de IA. [Registro da execução](../../evidencias/oc-10-005-autocomplete-offline.md)
