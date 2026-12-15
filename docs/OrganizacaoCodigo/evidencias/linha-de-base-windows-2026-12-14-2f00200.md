# Linha de base Windows antes das refatorações

O chat principal executou a linha de base em 14/12/2026 na revisão `2f0020066b195d058ee4d0cb3e94e3b877bbe981`, em Windows x64, configuração Debug, .NET SDK 10.0.405. As alterações de trabalho estavam em Markdown na árvore da reorganização. [Estado das tarefas](../STATUS.md).

| Verificação | Resultado |
| --- | --- |
| Restore da solução em modo travado | 18 projetos restaurados |
| Compilação da solução | Êxito, zero avisos e zero erros |
| UnitTests | 3.960 aprovados, 20 ignorados, zero falhas |
| Infrastructure.Agents.Tests | 403 aprovados, zero ignorados, zero falhas |

```powershell
dotnet restore EsilvaSoft.KapibaraStudio.slnx --locked-mode
dotnet build EsilvaSoft.KapibaraStudio.slnx --no-restore -p:UsedAvaloniaProducts=
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "TestCategory!=LocalModelIntegration"
dotnet test tests/EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests/EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests.csproj --no-build --no-restore --filter "TestCategory!=LocalModelIntegration"
```

O restore e a compilação terminaram com êxito após a execução com as permissões solicitadas pelo ambiente. A primeira tentativa no sandbox retornou falha sem diagnóstico. A opção de compilação suprime a telemetria do Avalonia conforme o repositório. Os 20 ignorados foram casos parametrizados de `SnapshotPathMatchesTheDirectPath`. Esta linha de base cobre apenas as duas suítes indicadas no Windows e serve à comparação de regressões. A homologação em Linux, a suíte de integração e a revisão visual têm evidências próprias.

## Recorte da fase de arquitetura

O filtro combinado de `AutocompleteArchitectureTests`, `AgentToolRegistryTests`, `AgentPermissionEvaluatorTests`, `ApplicationLanguageTests` e `AppUpdateSelectorTests` aprovou 136 casos, sem falhas nem ignorados, no build Debug desta linha de base. O filtro exercita o grafo e o comportamento atuais. As novas regras e cenários de caracterização têm critérios próprios.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "FullyQualifiedName~AutocompleteArchitectureTests|FullyQualifiedName~AgentToolRegistryTests|FullyQualifiedName~AgentPermissionEvaluatorTests|FullyQualifiedName~ApplicationLanguageTests|FullyQualifiedName~AppUpdateSelectorTests"
```

## Regressão após as guardas da fase 02

Com os testes de versão, isolamento entre abas, autorização, UUID e dependências integrados, os dois comandos de suíte da linha de base passaram novamente no Windows Debug. `UnitTests` aprovou 3.980 casos e ignorou 20, sem falhas. `Infrastructure.Agents.Tests` aprovou 403 casos, sem falhas nem ignorados. O aumento de 20 aprovações em `UnitTests` corresponde a 4 casos de atualização, 4 de abas, 1 de autorização, 3 de UUID e 8 da guarda de dependências. Após a prova de localização, o filtro manual de `UnitSystemBoundaryIntegrationTests` e o restore travado pelo cache local passaram novamente. Os demais testes manuais de IntegrationTests têm evidências próprias.
