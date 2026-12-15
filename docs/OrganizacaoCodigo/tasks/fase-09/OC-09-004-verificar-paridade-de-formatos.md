# OC-09-004 — Verificar paridade de formatos

[Fase 09](../../09-Fases/fase-09.md) · [Índice](../README.md) · [kapibara-write-nunit](../../skills/kapibara-write-nunit/SKILL.md)

**Estado** Concluída · **Prioridade** P2 · **Risco** Médio

**Responsável** Sol · **Revisão** Luna

[Dupla específica desta ficha](../README.md#subagentes) · Conferir nomes, contagens e referências contra os arquivos e resultados do lote.

**Dependências** — [OC-09-003](../../tasks/fase-09/OC-09-003-extrair-resolucao-de-traducoes.md).

## Objetivo e ponto de partida

Comparar chaves antes do fallback e analisar argumentos compostos inclusive chaves escapadas.

Na revisão inicial, [LocalizationViewModel](../../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/LocalizationViewModel.cs) está em `Desktop` (1957 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — IntegrationTests, UnitTests. A prova de referência é [LocalizationViewModelTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/LocalizationViewModelTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../05-Testes/estrategia-nunit.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de LocalizationViewModel antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Construir JSON de teste com nome repetido, argumento reordenado, índice inexistente e chaves escapadas.
3. Implementar somente a mudança delimitada pelo objetivo e conferir o impacto nos consumidores. Preservar chaves, API observável e formatos técnicos. Inspecionar PNGs dos quatro idiomas.
4. Compare descoberta antes e depois. Use HTTP falso e preserve Explicit e LocalModelIntegration nos casos reais. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] Duplicatas, chaves faltantes e índices incompatíveis falham com idioma e chave.
- [x] Cenários, filtro, quantidade executada e regressão capturada.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "FullyQualifiedName~LocalizationViewModelTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Restaurar catálogo e consumidor juntos. Repetir a troca de idioma com as preferências anteriores.

**Evidências e pendências** — Passaram 60 unitários, 20 integrações e uma integração explícita para o snapshot. As provas usam dados em memória para JSON inválido, duplicatas e paridade de formatos. [Registro da execução](../../evidencias/oc-09-004-paridade-de-formatos.md)
