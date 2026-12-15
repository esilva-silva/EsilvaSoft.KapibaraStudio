# OC-07-003 — Isolar gravação de perfil

[Fase 07](../../09-Fases/fase-07.md) · [Índice](../README.md) · [kapibara-review-security](../../skills/kapibara-review-security/SKILL.md)

**Estado** Concluída · **Prioridade** P1 · **Risco** Alto

**Responsável** Astra · **Revisão** Sol

[Dupla da skill](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-07-001](../../tasks/fase-07/OC-07-001-isolar-banco-local.md).

## Objetivo e ponto de partida

Exercitar falha entre gravação do segredo e referência de perfil com armazenamento falso.

Na revisão inicial, [IConnectionSecretStore](../../../../src/EsilvaSoft.KapibaraStudio.Application/IConnectionSecretStore.cs) está em `Application` (10 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — Infrastructure. A prova de referência é [SecureConnectionProfileSaveTests](../../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/SecureConnectionProfileSaveTests.cs) em `IntegrationTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../04-Seguranca/modelo-de-ameacas.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de IConnectionSecretStore antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Alternar falha no armazenamento protegido e na atualização do perfil verificando as referências em ambos os lados.
3. Implementar somente a mudança delimitada pelo objetivo e conferir o impacto nos consumidores. Proprietário LiteDB único, BSON, UUID, confirmações e auditoria preservados. Usar dados descartáveis.
4. Confira logs, persistência e auditoria sanitizados. Mantenha autenticação oficial e não reutilize tokens. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] Recuperação não perde referência anterior válida nem registra segredo.
- [x] Risco, controle observado, lacuna, severidade e teste de regressão.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. Integração manual fora do CI. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.IntegrationTests/EsilvaSoft.KapibaraStudio.IntegrationTests.csproj --no-build --no-restore --filter "FullyQualifiedName~SecureConnectionProfileSaveTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Interromper publicação. Guardar o estado recuperável e testar a versão anterior em cópia compatível antes de reverter adaptadores. Não rebaixar esquema em uso.

**Evidências e pendências** — Os três caminhos de cancelamento preservam o token sem expor o diagnóstico do cofre. As provas de compensação passaram. [Registro da execução](../../evidencias/oc-07-003-gravacao-protegida-de-perfil.md)
