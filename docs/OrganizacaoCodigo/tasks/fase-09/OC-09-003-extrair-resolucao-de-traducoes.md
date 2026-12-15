# OC-09-003 — Extrair resolução de traduções

[Fase 09](../../09-Fases/fase-09.md) · [Índice](../README.md) · [kapibara-localize](../../skills/kapibara-localize/SKILL.md)

**Estado** Concluída · **Prioridade** P2 · **Risco** Médio

**Responsável** Sol · **Revisão** Terra

[Dupla da skill](../README.md#subagentes) · Conferir a experiência no Desktop e apontar lacunas de evidência visual ou de interação.

**Dependências** — [OC-09-002](../../tasks/fase-09/OC-09-002-incorporar-recursos-json.md).

## Objetivo e ponto de partida

Encaminhar indexador e Resolve ao catálogo imutável com normalização existente.

Na revisão inicial, [LocExtension](../../../../src/EsilvaSoft.KapibaraStudio.Desktop/LocalizationExtension.cs) está em `Desktop` (40 linhas no arquivo, 2 declarações de tipo). Verificar consumidores internos e indiretos por DI ou binding. A prova de referência é [ApplicationLanguageTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/ApplicationLanguageTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../06-Internacionalizacao/catalogos-de-traducao.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de LocExtension antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Testar código ausente, código inválido e chave em falta só na cultura selecionada.
3. Implementar somente a mudança delimitada pelo objetivo e conferir o impacto nos consumidores. Preservar chaves, API observável e formatos técnicos. Inspecionar PNGs dos quatro idiomas.
4. Alterne idioma com janela aberta. Inspecione nomes acessíveis, textos longos e PNGs nos temas e escalas oficiais. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] Idioma inicial pt-BR, normalização inválida para en e chave ausente gera marcador duplo.
- [x] Diferenças por chave e evidência visual com contexto.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "(FullyQualifiedName~ApplicationLanguageTests|FullyQualifiedName~LocalizationEffectiveCatalogCharacterizationTests|FullyQualifiedName~LocalizationViewModelTests)&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Restaurar catálogo e consumidor juntos. Repetir a troca de idioma com as preferências anteriores.

**Evidências e pendências** — As duas camadas agora são somente leitura. Passaram 50 unitários, uma integração explícita com snapshots idênticos e 20 integrações selecionadas. [Registro da execução](../../evidencias/oc-09-003-resolucao-e-imutabilidade.md)
