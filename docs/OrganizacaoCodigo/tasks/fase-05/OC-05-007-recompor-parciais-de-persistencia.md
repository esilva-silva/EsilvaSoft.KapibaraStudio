# OC-05-007 — Recompor parciais de persistência

[Fase 05](../../09-Fases/fase-05.md) · [Índice](../README.md) · [kapibara-review-persistence](../../skills/kapibara-review-persistence/SKILL.md)

**Estado** Pendente · **Prioridade** P1 · **Risco** Alto

**Responsável** Astra · **Revisão** Sol

[Dupla da skill](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-05-006](../../tasks/fase-05/OC-05-006-separar-doubles-de-testes.md).

## Objetivo e ponto de partida

Substituir partes manuais por colaboradores por coleção com fachada delegante e dono único.

Na revisão inicial, [LiteDbConnectionProfileRepository](../../../../src/EsilvaSoft.KapibaraStudio.Infrastructure.System/LiteDbConnectionProfileRepository.cs) está em `Infrastructure.System` (108 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — Benchmarks, Infrastructure, IntegrationTests. A prova de referência é [LiteDbTeardownDiagnosticsTests](../../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/LiteDbTeardownDiagnosticsTests.cs) em `IntegrationTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../04-Seguranca/persistencia-e-recuperacao.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de LiteDbConnectionProfileRepository antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Mapear cada uma das 23 partes a uma coleção ou responsabilidade antes de delegar o acesso.
3. Implementar somente a mudança delimitada pelo objetivo e conferir o impacto nos consumidores. Manter só a declaração manual exigida por gerador. Evitar ampliar visibilidade.
4. Verifique opt-outs, JSON opt-in, migração aditiva e aviso de falha. Preserve o último estado recuperável. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [ ] Uma declaração manual e um encerramento do banco por contêiner.
- [ ] Matriz versão, falha, recuperação e risco de retorno.
- [ ] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. Integração manual fora do CI. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.IntegrationTests/EsilvaSoft.KapibaraStudio.IntegrationTests.csproj --no-build --no-restore --filter "FullyQualifiedName~LiteDbTeardownDiagnosticsTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Interromper publicação. Guardar o estado recuperável e testar a versão anterior em cópia compatível antes de reverter adaptadores. Não rebaixar esquema em uso.

**Evidências e pendências** — Sem execução registrada. Preencher o [modelo](../../templates/evidencia.md) com revisão, ambiente, resultado, lacuna e próximo passo. Aplicar o [checklist comum](../../CHECKLIST.md).
