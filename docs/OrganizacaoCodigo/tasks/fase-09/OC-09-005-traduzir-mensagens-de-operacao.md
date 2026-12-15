# OC-09-005 — Traduzir mensagens de operação

[Fase 09](../../09-Fases/fase-09.md) · [Índice](../README.md) · [kapibara-localize](../../skills/kapibara-localize/SKILL.md)

**Estado** Concluída · **Prioridade** P2 · **Risco** Médio

**Responsável** Sol · **Revisão** Terra

[Dupla da skill](../README.md#subagentes) · Conferir a experiência no Desktop e apontar lacunas de evidência visual ou de interação.

**Dependências** — [OC-09-004](../../tasks/fase-09/OC-09-004-verificar-paridade-de-formatos.md).

## Objetivo e ponto de partida

Migrar literais de estado para chaves com argumentos seguros sem traduzir detalhes do serviço.

Na revisão inicial, [OperationErrorMessages](../../../../src/EsilvaSoft.KapibaraStudio.Application/OperationErrorMessages.cs) está em `Application` (83 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — Desktop, Infrastructure, UnitTests. A prova de referência é [LocalizationUiTests](../../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/LocalizationUiTests.cs) em `IntegrationTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Na janela de permissões mantida aberta, conferir também a atualização de `agentPermissionsToolsReadOnly`, `agentPermissionsReadTool` e `agentPermissionsNoConsent`. A amostra Headless da fase 02 registrou esses textos em português após mudar a cultura. [Evidência da OC-02-008](../../evidencias/oc-02-008-2026-12-14-2f00200.md).

Na troca de idioma com erro já exibido, o painel de erros da execução na aba usa a categoria estável. Conferir também a descrição terminal na barra de operações e a mensagem de seleção do driver no cabeçalho do destino. Esses dois campos permaneceram em português no cenário em inglês da fase 06. [Evidência da OC-06-008](../../evidencias/oc-06-008-erros-retraduziveis.md)

Consultar [orientação técnica](../../06-Internacionalizacao/catalogos-de-traducao.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de OperationErrorMessages antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Capturar uma falha anterior à troca de idioma e separar os campos que precisam ser reapresentados.
3. Implementar somente a mudança delimitada pelo objetivo e conferir o impacto nos consumidores. Preservar chaves, API observável e formatos técnicos. Inspecionar PNGs dos quatro idiomas.
4. Alterne idioma com janela aberta. Inspecione nomes acessíveis, textos longos e PNGs nos temas e escalas oficiais. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] Trocar idioma após falha atualiza o rótulo mantendo dados e código técnico.
- [x] Diferenças por chave e evidência visual com contexto.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. Integração manual fora do CI. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.IntegrationTests/EsilvaSoft.KapibaraStudio.IntegrationTests.csproj --no-build --no-restore --filter "FullyQualifiedName~LocalizationUiTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Restaurar catálogo e consumidor juntos. Repetir a troca de idioma com as preferências anteriores.

**Evidências e pendências** — As 41 integrações finais passaram. Os PNGs confirmam barra terminal e permissões nos quatro idiomas. A prova de catálogo conservou todos os valores anteriores e identificou três novas chaves por idioma. [Registro da execução](../../evidencias/oc-09-005-mensagens-de-operacao.md)
