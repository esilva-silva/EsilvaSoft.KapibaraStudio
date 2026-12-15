# OC-02-008 — Proteger localização dinâmica

[Fase 02](../../09-Fases/fase-02.md) · [Índice](../README.md) · [kapibara-localize](../../skills/kapibara-localize/SKILL.md)

**Estado** Concluída · **Prioridade** P1 · **Risco** Médio

**Responsável** Sol · **Revisão** Terra

[Dupla da skill](../README.md#subagentes) · Conferir a experiência no Desktop e apontar lacunas de evidência visual ou de interação.

**Dependências** — [OC-02-002](../../tasks/fase-02/OC-02-002-proteger-isolamento-de-abas.md), [OC-02-003](../../tasks/fase-02/OC-02-003-proteger-recuperacao-de-sessao.md), [OC-02-004](../../tasks/fase-02/OC-02-004-proteger-autorizacao-das-ferramentas.md), [OC-02-005](../../tasks/fase-02/OC-02-005-proteger-identidade-bson.md), [OC-02-006](../../tasks/fase-02/OC-02-006-criar-guarda-de-dependencias.md), [OC-02-007](../../tasks/fase-02/OC-02-007-criar-guarda-de-tipos-por-arquivo.md).

## Objetivo e ponto de partida

Alternar idiomas com mensagens já abertas e simular chave desconhecida.

Na revisão inicial, [LocExtension](../../../../src/EsilvaSoft.KapibaraStudio.Desktop/LocalizationExtension.cs) está em `Desktop` (40 linhas no arquivo, 2 declarações de tipo). Verificar consumidores internos e indiretos por DI ou binding. A prova de referência é [LocalizationUiTests](../../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/LocalizationUiTests.cs) em `IntegrationTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../06-Internacionalizacao/catalogos-de-traducao.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de LocExtension antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Abrir uma tela com rótulos e mensagem de erro e trocar Language sem recriá-la.
3. Implementar o cenário na suíte pertinente e confirmar que ele detecta a regressão em um caso controlado. Usar fixtures isoladas sem alterar a seleção de CI ou goldens.
4. Alterne idioma com janela aberta. Inspecione nomes acessíveis, textos longos e PNGs nos temas e escalas oficiais. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] Nome acessível e texto mudam juntos e o marcador de ausência continua visível.
- [x] Diferenças por chave e evidência visual com contexto.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. Integração manual fora do CI. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.IntegrationTests/EsilvaSoft.KapibaraStudio.IntegrationTests.csproj --no-build --no-restore --filter "FullyQualifiedName~LocalizationUiTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter apenas a unidade alterada e seus chamadores. Repetir a caracterização mantendo fixtures válidas, formatos e proteções existentes.

**Evidências e pendências** — Sol acrescentou a prova na janela de permissões. Terra e o chat principal inspecionaram seis PNGs de uma matriz de 72. O filtro aprovou nove casos e o controle de binding de uma única leitura falhou na primeira troca de idioma. [Evidência](../../evidencias/oc-02-008-2026-12-14-2f00200.md).
