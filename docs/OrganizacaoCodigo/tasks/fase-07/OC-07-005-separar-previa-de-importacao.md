# OC-07-005 — Separar prévia de importação

[Fase 07](../../09-Fases/fase-07.md) · [Índice](../README.md) · [kapibara-refactor-class](../../skills/kapibara-refactor-class/SKILL.md)

**Estado** Concluída · **Prioridade** P1 · **Risco** Alto

**Responsável** Sol · **Revisão** Astra

[Dupla da skill](../README.md#subagentes) · Verificar riscos, invariantes e compatibilidade do lote antes do aceite.

**Dependências** — [OC-07-001](../../tasks/fase-07/OC-07-001-isolar-banco-local.md).

## Objetivo e ponto de partida

Separar inspeção do manifesto, conflitos e validação de destino da aplicação.

Na revisão inicial, [MongoDatabaseExportImportService](../../../../src/EsilvaSoft.KapibaraStudio.Infrastructure/MongoDatabaseExportImportService.cs) está em `Infrastructure` (1932 linhas no arquivo, 21 declarações de tipo). Outros projetos ou pastas com menções a conferir como consumidores — UnitTests. A prova de referência é [MongoDatabaseDefinitionImportPreviewTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/MongoDatabaseDefinitionImportPreviewTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../03-Padroes/classes-e-metodos.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de MongoDatabaseExportImportService antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Montar manifestos com colisão de nomes, definição inválida e dependência de view não atendida.
3. Implementar somente a mudança delimitada pelo objetivo e conferir o impacto nos consumidores. Proprietário LiteDB único, BSON, UUID, confirmações e auditoria preservados. Usar dados descartáveis.
4. Delegue pela fachada, execute a mesma caracterização e só retire o caminho anterior quando equivalente. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] Prévia inválida não escreve e identifica o item incompatível.
- [x] Responsabilidade extraída, diferença de métricas e resultado dos cenários.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "FullyQualifiedName~MongoDatabaseDefinitionImportPreviewTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Interromper publicação. Guardar o estado recuperável e testar a versão anterior em cópia compatível antes de reverter adaptadores. Não rebaixar esquema em uso.

**Evidências e pendências** — A linha de base passou com a prova de leitura sem despacho e recusa de pacote com bytes alterados. Os mesmos cenários passaram após a extração e a revisão de gates e ordem. [Registro da execução](../../evidencias/oc-07-005-previa-logica-de-importacao.md)
