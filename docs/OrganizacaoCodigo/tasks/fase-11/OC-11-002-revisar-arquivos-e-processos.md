# OC-11-002 — Revisar arquivos e processos

[Fase 11](../../09-Fases/fase-11.md) · [Índice](../README.md) · [kapibara-review-security](../../skills/kapibara-review-security/SKILL.md)

**Estado** Concluída · **Prioridade** P1 · **Risco** Alto

**Responsável** Astra · **Revisão** Sol

[Dupla da skill](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-11-001](../../tasks/fase-11/OC-11-001-auditar-privacidade-ponta-a-ponta.md).

## Objetivo e ponto de partida

Testar recusa de destino divergente e conflito após confirmação em diretório descartável.

Na revisão inicial, [IAgentWorkspaceFileCreator](../../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/IAgentWorkspaceFileCreator.cs) está em `Application` (12 linhas no arquivo, 2 declarações de tipo). Outros projetos ou pastas com menções a conferir como consumidores — Infrastructure, Infrastructure.System, UnitTests. A prova de referência é [AgentWorkspaceFileCreationIntegrationTests](../../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/AgentWorkspaceFileCreationIntegrationTests.cs) em `IntegrationTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../04-Seguranca/modelo-de-ameacas.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de IAgentWorkspaceFileCreator antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Ocupar o caminho confirmado entre a prévia e a publicação e conferir integridade do conteúdo original.
3. Confrontar os resultados observados com o contrato e documentar divergências de IAgentWorkspaceFileCreator. Dados sintéticos e logs sanitizados. Medições de desempenho exclusivamente locais.
4. Confira logs, persistência e auditoria sanitizados. Mantenha autenticação oficial e não reutilize tokens. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] Só conteúdo confirmado é criado de forma exclusiva e arquivo preexistente permanece intacto.
- [x] Risco, controle observado, lacuna, severidade e teste de regressão.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. Integração manual fora do CI. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.IntegrationTests/EsilvaSoft.KapibaraStudio.IntegrationTests.csproj --no-build --no-restore --filter "FullyQualifiedName~AgentWorkspaceFileCreationIntegrationTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter apenas a unidade alterada e seus chamadores. Repetir a caracterização mantendo fixtures válidas, formatos e proteções existentes.

**Evidências e pendências** — [Conflito na publicação e fronteira de processo](../../evidencias/oc-11-002-arquivos-e-processos.md). O ensaio injeta a ocupação antes da sondagem final. A publicação sem sobrescrita foi conferida também na revisão estática.
