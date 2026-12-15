# OC-09-006 — Atualizar nomes acessíveis

[Fase 09](../../09-Fases/fase-09.md) · [Índice](../README.md) · [kapibara-review-mvvm](../../skills/kapibara-review-mvvm/SKILL.md)

**Estado** Concluída · **Prioridade** P2 · **Risco** Médio

**Responsável** Terra · **Revisão** Sol

[Dupla da skill](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-09-005](../../tasks/fase-09/OC-09-005-traduzir-mensagens-de-operacao.md).

## Objetivo e ponto de partida

Propagar alteração para bindings existentes e nomes de automação inclusive temas e seletor.

Na revisão inicial, [LocExtension](../../../../src/EsilvaSoft.KapibaraStudio.Desktop/LocalizationExtension.cs) está em `Desktop` (40 linhas no arquivo, 2 declarações de tipo). Verificar consumidores internos e indiretos por DI ou binding. A prova de referência é [WorkspaceLocalizationRenderingTests](../../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/WorkspaceLocalizationRenderingTests.cs) em `IntegrationTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../05-Testes/testes-de-interface.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de LocExtension antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Verificar o seletor, tema, dica de opção bloqueada e nomes de automação com a janela já aberta.
3. Implementar somente a mudança delimitada pelo objetivo e conferir o impacto nos consumidores. Preservar chaves, API observável e formatos técnicos. Inspecionar PNGs dos quatro idiomas.
4. Teste Esc no modal, F6 no editor e retorno de foco. Examine PNGs reais e diferencie ensaio nativo. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] Texto e nome acessível acompanham os quatro idiomas sem truncar comandos.
- [x] Matriz de ações, destinatários, foco e regressões visuais.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. Integração manual fora do CI. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.IntegrationTests/EsilvaSoft.KapibaraStudio.IntegrationTests.csproj --no-build --no-restore --filter "FullyQualifiedName~WorkspaceLocalizationRenderingTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Restaurar catálogo e consumidor juntos. Repetir a troca de idioma com as preferências anteriores.

**Evidências e pendências** — Passaram 32 integrações. Os quatro PNGs mínimos foram inspecionados. A janela de licenças conserva os avisos técnicos e traduz seus textos e nomes acessíveis enquanto está aberta. [Registro da execução](../../evidencias/oc-09-006-nomes-de-licencas.md)
