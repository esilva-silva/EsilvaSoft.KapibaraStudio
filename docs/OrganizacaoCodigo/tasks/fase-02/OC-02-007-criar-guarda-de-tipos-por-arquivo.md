# OC-02-007 — Criar guarda de tipos por arquivo

[Fase 02](../../09-Fases/fase-02.md) · [Índice](../README.md) · [kapibara-test-architecture](../../skills/kapibara-test-architecture/SKILL.md)

**Estado** Concluída · **Prioridade** P2 · **Risco** Médio

**Responsável** Sol · **Revisão** Luna

[Dupla específica desta ficha](../README.md#subagentes) · Conferir nomes, contagens e referências contra os arquivos e resultados do lote.

**Dependências** — [OC-02-001](../../tasks/fase-02/OC-02-001-caracterizar-contratos-de-dominio.md).

## Objetivo e ponto de partida

Comparar declarações manuais com inventário por símbolo e caminho.

Na revisão inicial, [ApplicationLanguage](../../../../src/EsilvaSoft.KapibaraStudio.Core/ApplicationLanguage.cs) está em `Core` (41 linhas no arquivo, 2 declarações de tipo). Outros projetos ou pastas com menções a conferir como consumidores — Desktop. A prova de referência é [UnitSystemBoundaryIntegrationTests](../../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/UnitSystemBoundaryIntegrationTests.cs) em `IntegrationTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../05-Testes/testes-de-arquitetura.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de ApplicationLanguage antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Analisar duas declarações no topo, uma aninhada e um partial de gerador em fontes sintéticas isoladas.
3. Implementar o cenário na suíte pertinente e confirmar que ele detecta a regressão em um caso controlado. Usar fixtures isoladas sem alterar a seleção de CI ou goldens.
4. Comparar por símbolo a lista de violações com a revisão anterior e inspecionar exclusões de geradores. Executar a guarda localmente.

## Prova e aceite

- [x] Novo aninhamento, segundo tipo e fragmento manual falham sem penalizar geradores.
- [x] Relatório de violações e exceções delimitadas com prova de detecção.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. Integração manual fora do CI. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.IntegrationTests/EsilvaSoft.KapibaraStudio.IntegrationTests.csproj --no-build --no-restore --filter "FullyQualifiedName~UnitSystemBoundaryIntegrationTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter apenas a unidade alterada e seus chamadores. Repetir a caracterização mantendo fixtures válidas, formatos e proteções existentes.

**Evidências e pendências** — Sol implementou a guarda e Luna revisou a baseline e os casos. O filtro manual aprovou 15 casos. A lista de 1.672 ocorrências foi reproduzida byte a byte e a injeção de dois arquivos em cópia sem Git detectou regressões das três regras. [Evidência](../../evidencias/oc-02-007-baseline-tipos.md).
