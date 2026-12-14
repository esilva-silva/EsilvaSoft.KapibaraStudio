# OC-04-003 — Separar segurança e segredos

[Fase 04](../../09-Fases/fase-04.md) · [Índice](../README.md) · [kapibara-review-security](../../skills/kapibara-review-security/SKILL.md)

**Estado** Pendente · **Prioridade** P1 · **Risco** Alto

**Responsável** Astra · **Revisão** Sol

[Dupla da skill](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-04-001](../../tasks/fase-04/OC-04-001-isolar-operacoes-acompanhadas.md).

## Objetivo e ponto de partida

Fechar contratos de Security.Abstractions sobre estados de leitura, gravação e indisponibilidade.

Na revisão inicial, [ISecretStore](../../../../src/EsilvaSoft.KapibaraStudio.Application/ISecretStore.cs) está em `Application` (20 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — Desktop, Infrastructure, Infrastructure.Agents, Infrastructure.System, IntegrationTests, KapiLab, KapiLab.Tests, TestSupport, UnitTests. A prova de referência é [SecretStoreContractsTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/SecretStoreContractsTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../04-Seguranca/modelo-de-ameacas.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de ISecretStore antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Separar a identidade opaca do segredo do mecanismo nativo de armazenamento de cada plataforma.
3. Implementar somente a mudança delimitada pelo objetivo e conferir o impacto nos consumidores. Demonstrar consumidor e ausência de ciclos antes de criar projeto.
4. Confira logs, persistência e auditoria sanitizados. Mantenha autenticação oficial e não reutilize tokens. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [ ] Ausência e falha continuam distinguíveis sem expor handles nativos.
- [ ] Risco, controle observado, lacuna, severidade e teste de regressão.
- [ ] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "FullyQualifiedName~SecretStoreContractsTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter em conjunto referências, arquivos movidos, solução e locks do lote. Recompilar todos os clientes e verificar identidades de tipos.

**Evidências e pendências** — Sem execução registrada. Preencher o [modelo](../../templates/evidencia.md) com revisão, ambiente, resultado, lacuna e próximo passo. Aplicar o [checklist comum](../../CHECKLIST.md).
