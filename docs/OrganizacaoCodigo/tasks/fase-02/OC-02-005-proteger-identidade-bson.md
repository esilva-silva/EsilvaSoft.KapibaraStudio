# OC-02-005 — Proteger identidade BSON

[Fase 02](../../09-Fases/fase-02.md) · [Índice](../README.md) · [kapibara-write-nunit](../../skills/kapibara-write-nunit/SKILL.md)

**Estado** Concluída · **Prioridade** P2 · **Risco** Médio

**Responsável** Sol · **Revisão** Astra

[Dupla da skill](../README.md#subagentes) · Verificar riscos, invariantes e compatibilidade do lote antes do aceite.

**Dependências** — [OC-02-001](../../tasks/fase-02/OC-02-001-caracterizar-contratos-de-dominio.md).

## Objetivo e ponto de partida

Exercitar ida e volta de UUID, subtipo e Extended JSON.

Na revisão inicial, [IdentifierRepresentationService](../../../../src/EsilvaSoft.KapibaraStudio.Core/IdentifierRepresentationService.cs) está em `Core` (245 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — Desktop, Infrastructure, IntegrationTests, UnitTests. A prova de referência é [UuidCodecTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/UuidCodecTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../05-Testes/estrategia-nunit.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de IdentifierRepresentationService antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Montar vetores fixos com ordem de bytes sensível a endianness e conferir o subtipo BSON.
3. Implementar o cenário na suíte pertinente e confirmar que ele detecta a regressão em um caso controlado. Usar fixtures isoladas sem alterar a seleção de CI ou goldens.
4. Compare descoberta antes e depois. Use HTTP falso e preserve Explicit e LocalModelIntegration nos casos reais. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] Tipo, bytes e representação configurada sobrevivem à conversão.
- [x] Cenários, filtro, quantidade executada e regressão capturada.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "FullyQualifiedName~UuidCodecTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter apenas a unidade alterada e seus chamadores. Repetir a caracterização mantendo fixtures válidas, formatos e proteções existentes.

**Evidências e pendências** — Sol acrescentou vetores fixos por perfil e modo, Astra revisou e o chat principal confirmou 33 casos aprovados. A troca deliberada da política de apresentação falhou nos três casos novos em cópia isolada. [Evidência](../../evidencias/oc-02-005-2026-12-14-2f00200.md).
