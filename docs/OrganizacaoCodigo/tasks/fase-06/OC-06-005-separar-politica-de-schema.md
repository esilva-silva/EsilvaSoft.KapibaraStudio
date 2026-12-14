# OC-06-005 — Separar política de schema

[Fase 06](../../09-Fases/fase-06.md) · [Índice](../README.md) · [kapibara-review-security](../../skills/kapibara-review-security/SKILL.md)

**Estado** Pendente · **Prioridade** P1 · **Risco** Alto

**Responsável** Astra · **Revisão** Sol

[Dupla da skill](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-06-001](../../tasks/fase-06/OC-06-001-extrair-preparacao-de-solicitacoes.md).

## Objetivo e ponto de partida

Distinguir consentimento, aprendizado humano e leitura de metadados locais.

Na revisão inicial, [SchemaLearningService](../../../../src/EsilvaSoft.KapibaraStudio.Application/SchemaLearning/SchemaLearningService.cs) está em `Application` (61 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — Desktop, Infrastructure, IntegrationTests, UnitTests. A prova de referência é [SchemaLearningCoordinatorPolicyTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/SchemaLearningCoordinatorPolicyTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../04-Seguranca/modelo-de-ameacas.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de SchemaLearningService antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Intercalar revogação de consentimento e chegada da tarefa de aprendizado iniciada anteriormente.
3. Implementar somente a mudança delimitada pelo objetivo e conferir o impacto nos consumidores. Conservar destino e opções capturados antes do primeiro await.
4. Confira logs, persistência e auditoria sanitizados. Mantenha autenticação oficial e não reutilize tokens. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [ ] Opt-out bloqueia aprendizado e ferramenta de agente não inicia amostragem.
- [ ] Risco, controle observado, lacuna, severidade e teste de regressão.
- [ ] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "FullyQualifiedName~SchemaLearningCoordinatorPolicyTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter apenas a unidade alterada e seus chamadores. Repetir a caracterização mantendo fixtures válidas, formatos e proteções existentes.

**Evidências e pendências** — Sem execução registrada. Preencher o [modelo](../../templates/evidencia.md) com revisão, ambiente, resultado, lacuna e próximo passo. Aplicar o [checklist comum](../../CHECKLIST.md).
