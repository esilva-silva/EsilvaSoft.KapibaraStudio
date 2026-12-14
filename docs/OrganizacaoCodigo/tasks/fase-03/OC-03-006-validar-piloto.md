# OC-03-006 — Validar piloto

[Fase 03](../../09-Fases/fase-03.md) · [Índice](../README.md) · [kapibara-validate-task](../../skills/kapibara-validate-task/SKILL.md)

**Estado** Pendente · **Prioridade** P1 · **Risco** Alto

**Responsável** Astra · **Revisão** Terra

[Dupla específica desta ficha](../README.md#subagentes) · Conferir a experiência no Desktop e apontar lacunas de evidência visual ou de interação.

**Dependências** — [OC-03-005](../../tasks/fase-03/OC-03-005-atualizar-consumidores.md).

## Objetivo e ponto de partida

Comparar assemblies, aviso e falhas com o registro prévio.

Na revisão inicial, [IAppUpdateService](../../../../src/EsilvaSoft.KapibaraStudio.Application/IAppUpdateService.cs) está em `Application` (25 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — Desktop, Infrastructure, IntegrationTests. A prova de referência é [AppUpdateUiTests](../../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/AppUpdateUiTests.cs) em `IntegrationTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../07-Qualidade/criterios-de-aceite.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de IAppUpdateService antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Confrontar o contrato original com o diff público e o registro de eventos antes e depois do piloto.
3. Confrontar os resultados observados com o contrato e documentar divergências de IAppUpdateService. Preservar IAppUpdateService e ApplicationOperationScope em Application. Não instalar atualizações.
4. Verifique links e escopo no Git. Mantenha bloqueio quando faltar prova e registre o próximo passo. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [ ] Nenhum ciclo ou mudança de assinatura e instalação continua posterior ao encerramento.
- [ ] Parecer por critério e estado justificado sem promover fase do MVP.
- [ ] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. Integração manual fora do CI. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.IntegrationTests/EsilvaSoft.KapibaraStudio.IntegrationTests.csproj --no-build --no-restore --filter "FullyQualifiedName~AppUpdateUiTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter em conjunto referências, arquivos movidos, solução e locks do lote. Recompilar todos os clientes e verificar identidades de tipos.

**Evidências e pendências** — Sem execução registrada. Preencher o [modelo](../../templates/evidencia.md) com revisão, ambiente, resultado, lacuna e próximo passo. Aplicar o [checklist comum](../../CHECKLIST.md).
