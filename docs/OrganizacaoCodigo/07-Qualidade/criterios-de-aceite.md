# Quando encerrar uma ficha

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-03-006](../tasks/fase-03/OC-03-006-validar-piloto.md) · [OC-12-005](../tasks/fase-12/OC-12-005-consolidar-evidencias.md)

Exigir dependências concluídas, resultado observável, provas ligadas ao commit e ausência de mudanças fora do escopo. Um filtro sem testes, execução ignorada ou plataforma faltante é pendência. Documentar falhas anteriores comparando a mesma seleção antes e depois.

No [registro](../templates/evidencia.md) ligar cada critério à prova. Marcar Em validação enquanto houver verificações em curso. Se faltar recurso, marcar Bloqueada e anotar impacto e retomada. Somente concluir depois de revisar compatibilidade, segurança e [checklist](../CHECKLIST.md).

**Referências na revisão inicial** — [IAppUpdateService](../../../src/EsilvaSoft.KapibaraStudio.Application/IAppUpdateService.cs) · [AppUpdateUiTests](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/AppUpdateUiTests.cs) · [App](../../../src/EsilvaSoft.KapibaraStudio.Desktop/App.AgentAccountOperations.cs) · [UnitSystemBoundaryIntegrationTests](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/UnitSystemBoundaryIntegrationTests.cs).
