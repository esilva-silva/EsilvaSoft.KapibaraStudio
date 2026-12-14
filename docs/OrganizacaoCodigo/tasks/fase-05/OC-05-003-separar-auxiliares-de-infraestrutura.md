# OC-05-003 — Separar auxiliares de infraestrutura

[Fase 05](../../09-Fases/fase-05.md) · [Índice](../README.md) · [kapibara-split-types](../../skills/kapibara-split-types/SKILL.md)

**Estado** Pendente · **Prioridade** P2 · **Risco** Médio

**Responsável** Sol · **Revisão** Astra

[Dupla específica desta ficha](../README.md#subagentes) · Verificar riscos, invariantes e compatibilidade do lote antes do aceite.

**Dependências** — [OC-05-002](../../tasks/fase-05/OC-05-002-desagrupar-tipos-de-aplicacao.md).

## Objetivo e ponto de partida

Extrair DefinitionRestoreTracker e auxiliares aninhados com entradas explícitas.

Na revisão inicial, [MongoDatabaseExportImportService](../../../../src/EsilvaSoft.KapibaraStudio.Infrastructure/MongoDatabaseExportImportService.cs) está em `Infrastructure` (1932 linhas no arquivo, 21 declarações de tipo). Outros projetos ou pastas com menções a conferir como consumidores — UnitTests. A prova de referência é [MongoDatabaseExportImportTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/MongoDatabaseExportImportTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../03-Padroes/organizacao-arquivos.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de MongoDatabaseExportImportService antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Listar campos externos utilizados pelo rastreador de restauração e passá-los por construtor sem expor o serviço inteiro.
3. Implementar somente a mudança delimitada pelo objetivo e conferir o impacto nos consumidores. Manter só a declaração manual exigida por gerador. Evitar ampliar visibilidade.
4. Preserve uma declaração manual exigida por gerador e confira XAML, reflexão e descoberta NUnit. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [ ] Relatório conserva identidade e ordem sem tornar o rastreador público.
- [ ] Mapa tipo-arquivo e prova sintática sem aumento de API pública.
- [ ] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "FullyQualifiedName~MongoDatabaseExportImportTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter apenas a unidade alterada e seus chamadores. Repetir a caracterização mantendo fixtures válidas, formatos e proteções existentes.

**Evidências e pendências** — Sem execução registrada. Preencher o [modelo](../../templates/evidencia.md) com revisão, ambiente, resultado, lacuna e próximo passo. Aplicar o [checklist comum](../../CHECKLIST.md).
