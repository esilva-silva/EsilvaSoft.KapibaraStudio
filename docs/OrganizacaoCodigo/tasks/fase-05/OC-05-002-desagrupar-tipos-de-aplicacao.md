# OC-05-002 — Desagrupar tipos de aplicação

[Fase 05](../../09-Fases/fase-05.md) · [Índice](../README.md) · [kapibara-split-types](../../skills/kapibara-split-types/SKILL.md)

**Estado** Pendente · **Prioridade** P2 · **Risco** Médio

**Responsável** Sol · **Revisão** Luna

[Dupla da skill](../README.md#subagentes) · Conferir nomes, contagens e referências contra os arquivos e resultados do lote.

**Dependências** — [OC-05-001](../../tasks/fase-05/OC-05-001-separar-tipos-do-dominio.md).

## Objetivo e ponto de partida

Extrair registros e enums de assinaturas em Application sem renomear parâmetros posicionais.

Na revisão inicial, [IAutocompleteService](../../../../src/EsilvaSoft.KapibaraStudio.Application/IAutocompleteService.cs) está em `Application` (50 linhas no arquivo, 2 declarações de tipo). Outros projetos ou pastas com menções a conferir como consumidores — Desktop, Infrastructure, IntegrationTests, KapiLab, KapiLab.Tests, TestSupport, UnitTests. A prova de referência é [AutocompleteReliabilityTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AutocompleteReliabilityTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../03-Padroes/organizacao-arquivos.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de IAutocompleteService antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Enumerar os usos de cada record de entrada e saída e conferir argumentos nomeados.
3. Implementar somente a mudança delimitada pelo objetivo e conferir o impacto nos consumidores. Manter só a declaração manual exigida por gerador. Evitar ampliar visibilidade.
4. Preserve uma declaração manual exigida por gerador e confira XAML, reflexão e descoberta NUnit. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [ ] Contratos de sugestões compilam com igualdade e desconstrução preservadas.
- [ ] Mapa tipo-arquivo e prova sintática sem aumento de API pública.
- [ ] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "FullyQualifiedName~AutocompleteReliabilityTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter apenas a unidade alterada e seus chamadores. Repetir a caracterização mantendo fixtures válidas, formatos e proteções existentes.

**Evidências e pendências** — Sem execução registrada. Preencher o [modelo](../../templates/evidencia.md) com revisão, ambiente, resultado, lacuna e próximo passo. Aplicar o [checklist comum](../../CHECKLIST.md).
