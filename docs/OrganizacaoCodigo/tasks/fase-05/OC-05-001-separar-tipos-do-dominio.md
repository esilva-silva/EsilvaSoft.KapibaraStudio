# OC-05-001 — Separar tipos do domínio

[Fase 05](../../09-Fases/fase-05.md) · [Índice](../README.md) · [kapibara-split-types](../../skills/kapibara-split-types/SKILL.md)

**Estado** Pendente · **Prioridade** P1 · **Risco** Médio

**Responsável** Sol · **Revisão** Luna

[Dupla da skill](../README.md#subagentes) · Conferir nomes, contagens e referências contra os arquivos e resultados do lote.

**Dependências** — [OC-04-009](../../tasks/fase-04/OC-04-009-fechar-contratos-de-localizacao.md).

## Objetivo e ponto de partida

Extrair ApplicationLanguages e demais declarações adjacentes em Core por símbolo.

Na revisão inicial, [ApplicationLanguage](../../../../src/EsilvaSoft.KapibaraStudio.Core/ApplicationLanguage.cs) está em `Core` (41 linhas no arquivo, 2 declarações de tipo). Outros projetos ou pastas com menções a conferir como consumidores — Desktop. A prova de referência é [ApplicationLanguageTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/ApplicationLanguageTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../03-Padroes/organizacao-arquivos.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de ApplicationLanguage antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Separar o record de idioma do catálogo estático e repetir a busca nos arquivos de Core com mais de um tipo.
3. Implementar somente a mudança delimitada pelo objetivo e conferir o impacto nos consumidores. Manter só a declaração manual exigida por gerador. Evitar ampliar visibilidade.
4. Preserve uma declaração manual exigida por gerador e confira XAML, reflexão e descoberta NUnit. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [ ] Arquivos nomeados pelos tipos e mesmos códigos canônicos inclusive fallback.
- [ ] Mapa tipo-arquivo e prova sintática sem aumento de API pública.
- [ ] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "FullyQualifiedName~ApplicationLanguageTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter apenas a unidade alterada e seus chamadores. Repetir a caracterização mantendo fixtures válidas, formatos e proteções existentes.

**Evidências e pendências** — Sem execução registrada. Preencher o [modelo](../../templates/evidencia.md) com revisão, ambiente, resultado, lacuna e próximo passo. Aplicar o [checklist comum](../../CHECKLIST.md).
