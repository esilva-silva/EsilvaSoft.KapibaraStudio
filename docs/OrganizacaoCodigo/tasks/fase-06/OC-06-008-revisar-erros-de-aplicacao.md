# OC-06-008 — Revisar erros de aplicação

[Fase 06](../../09-Fases/fase-06.md) · [Índice](../README.md) · [kapibara-refactor-class](../../skills/kapibara-refactor-class/SKILL.md)

**Estado** Pendente · **Prioridade** P1 · **Risco** Médio

**Responsável** Sol · **Revisão** Terra

[Dupla específica desta ficha](../README.md#subagentes) · Conferir a experiência no Desktop e apontar lacunas de evidência visual ou de interação.

**Dependências** — [OC-06-002](../../tasks/fase-06/OC-06-002-isolar-historico-de-consultas.md), [OC-06-003](../../tasks/fase-06/OC-06-003-decompor-acompanhamento-de-operacoes.md), [OC-06-004](../../tasks/fase-06/OC-06-004-isolar-coordenacao-de-profiler.md), [OC-06-005](../../tasks/fase-06/OC-06-005-separar-politica-de-schema.md), [OC-06-006](../../tasks/fase-06/OC-06-006-isolar-sugestoes-assincronas.md), [OC-06-007](../../tasks/fase-06/OC-06-007-revisar-composicao-de-servicos.md).

## Objetivo e ponto de partida

Separar motivo estável e dados seguros do texto exibido, distinguindo timeout e cancelamento.

Na revisão inicial, [OperationErrorMessages](../../../../src/EsilvaSoft.KapibaraStudio.Application/OperationErrorMessages.cs) está em `Application` (83 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — Desktop, Infrastructure, UnitTests. A prova de referência é [WorkspaceBehaviorTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/WorkspaceBehaviorTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../03-Padroes/classes-e-metodos.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de OperationErrorMessages antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Catalogar mensagens que carregam detalhes externos e definir chave estável e argumentos permitidos.
3. Confrontar os resultados observados com o contrato e documentar divergências de OperationErrorMessages. Conservar destino e opções capturados antes do primeiro await.
4. Delegue pela fachada, execute a mesma caracterização e só retire o caminho anterior quando equivalente. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [ ] Interface consegue retraduzir mensagem sem perder causa nem revelar dados.
- [ ] Responsabilidade extraída, diferença de métricas e resultado dos cenários.
- [ ] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "FullyQualifiedName~WorkspaceBehaviorTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter apenas a unidade alterada e seus chamadores. Repetir a caracterização mantendo fixtures válidas, formatos e proteções existentes.

**Evidências e pendências** — Sem execução registrada. Preencher o [modelo](../../templates/evidencia.md) com revisão, ambiente, resultado, lacuna e próximo passo. Aplicar o [checklist comum](../../CHECKLIST.md).
