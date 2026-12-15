# OC-09-002 — Incorporar recursos JSON

[Fase 09](../../09-Fases/fase-09.md) · [Índice](../README.md) · [kapibara-localize](../../skills/kapibara-localize/SKILL.md)

**Estado** Concluída · **Prioridade** P2 · **Risco** Médio

**Responsável** Sol · **Revisão** Luna

[Dupla específica desta ficha](../README.md#subagentes) · Conferir nomes, contagens e referências contra os arquivos e resultados do lote.

**Dependências** — [OC-09-001](../../tasks/fase-09/OC-09-001-definir-catalogo-efetivo.md).

## Objetivo e ponto de partida

Distribuir seis arquivos UTF-8 por idioma em recursos incorporados com nomes determinísticos.

Na revisão inicial, [LocalizationViewModel](../../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/LocalizationViewModel.cs) está em `Desktop` (1957 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — IntegrationTests, UnitTests. A prova de referência é [LocalizationViewModelTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/LocalizationViewModelTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../06-Internacionalizacao/catalogos-de-traducao.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de LocalizationViewModel antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Enumerar os nomes de recurso no assembly publicado e comparar as seis famílias por cultura.
3. Implementar somente a mudança delimitada pelo objetivo e conferir o impacto nos consumidores. Preservar chaves, API observável e formatos técnicos. Inspecionar PNGs dos quatro idiomas.
4. Alterne idioma com janela aberta. Inspecione nomes acessíveis, textos longos e PNGs nos temas e escalas oficiais. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] 24 recursos carregam no pacote sem depender do diretório atual ou arquivos externos.
- [x] Diferenças por chave e evidência visual com contexto.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "FullyQualifiedName~LocalizationViewModelTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Restaurar catálogo e consumidor juntos. Repetir a troca de idioma com as preferências anteriores.

**Evidências e pendências** — Passaram 38 unitários, 15 guardas e uma integração explícita com snapshots idênticos. Os pacotes Release no Windows e no Ubuntu WSL carregaram os 24 catálogos e o índice a partir de diretórios vazios. [Registro da execução](../../evidencias/oc-09-002-recursos-incorporados.md)
