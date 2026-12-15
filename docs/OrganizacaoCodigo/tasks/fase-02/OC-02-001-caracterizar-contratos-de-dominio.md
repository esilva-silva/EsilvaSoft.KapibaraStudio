# OC-02-001 — Caracterizar contratos de domínio

[Fase 02](../../09-Fases/fase-02.md) · [Índice](../README.md) · [kapibara-write-nunit](../../skills/kapibara-write-nunit/SKILL.md)

**Estado** Concluída · **Prioridade** P1 · **Risco** Médio

**Responsável** Sol · **Revisão** Luna

[Dupla específica desta ficha](../README.md#subagentes) · Conferir nomes, contagens e referências contra os arquivos e resultados do lote.

**Dependências** — [OC-01-007](../../tasks/fase-01/OC-01-007-registrar-estrategia-de-compatibilidade.md).

## Objetivo e ponto de partida

Cobrir comparação de versões e seleção de artefato por plataforma.

Na revisão inicial, [AppVersion](../../../../src/EsilvaSoft.KapibaraStudio.Core/AppVersion.cs) está em `Core` (94 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — Application, Desktop, Infrastructure, Infrastructure.System, IntegrationTests, UnitTests. A prova de referência é [AppUpdateSelectorTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AppUpdateSelectorTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../05-Testes/estrategia-nunit.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de AppVersion antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Usar uma tabela de versões iguais, anteriores e posteriores com mesmo produto e RIDs distintos.
3. Implementar o cenário na suíte pertinente e confirmar que ele detecta a regressão em um caso controlado. Usar fixtures isoladas sem alterar a seleção de CI ou goldens.
4. Compare descoberta antes e depois. Use HTTP falso e preserve Explicit e LocalModelIntegration nos casos reais. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] Versão anterior e artefato incompatível nunca são selecionados como atualização válida.
- [x] Cenários, filtro, quantidade executada e regressão capturada.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "FullyQualifiedName~AppUpdateSelectorTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter apenas a unidade alterada e seus chamadores. Repetir a caracterização mantendo fixtures válidas, formatos e proteções existentes.

**Evidências e pendências** — Sol acrescentou a matriz e Luna conferiu a cobertura. O chat principal aprovou 12 casos e demonstrou quatro falhas esperadas no controle que admite downgrade. [Evidência](../../evidencias/oc-02-001-2026-12-14-2f00200.md).
