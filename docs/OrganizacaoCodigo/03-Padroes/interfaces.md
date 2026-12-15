# Interfaces orientadas a consumidores

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-01-003](../tasks/fase-01/OC-01-003-classificar-interfaces.md) · [OC-04-007](../tasks/fase-04/OC-04-007-delimitar-contratos-do-console.md)

IConsoleDatabaseSessionFactory cria sessões e IConsoleDatabaseSession define seu uso e descarte. Testar o que o consumidor pode observar quando a sessão falha. Evitar incluir métodos administrativos só porque o adaptador os oferece.

Uma fronteira de I/O, variação de implementação ou substituição em teste de comportamento justifica a porta. Para um valor como AppVersion, manter o tipo concreto. Evitar classes base comuns que exponham detalhes do driver.

**Referências na revisão inicial** — [IConsoleDatabaseSession](../../../src/Abstractions/EsilvaSoft.KapibaraStudio.Console.Abstractions/IConsoleDatabaseSession.cs) · [ConsoleRuntimeTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/ConsoleRuntimeTests.cs) · [IConsoleDatabaseSessionFactory](../../../src/Abstractions/EsilvaSoft.KapibaraStudio.Console.Abstractions/IConsoleDatabaseSessionFactory.cs) · [ConsoleWorkspaceTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/ConsoleWorkspaceTests.cs).
