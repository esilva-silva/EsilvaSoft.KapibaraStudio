# Análise estática incremental

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-02-006](../tasks/fase-02/OC-02-006-criar-guarda-de-dependencias.md) · [OC-02-007](../tasks/fase-02/OC-02-007-criar-guarda-de-tipos-por-arquivo.md)

A [base de build](../../../Directory.Build.props) já habilita nullable, TreatWarningsAsErrors e latest-recommended. Inventariar supressões e manter os analisadores ligados. Avaliar novos diagnósticos em um contexto e registrar falsos positivos antes de estabelecer bloqueio.

Usar análise sintática para estrutura e semântica para referências, aridade e tipos parciais. Não confundir código com atributos geradores e arquivo gerado. Testar uma violação real em fixture isolada e impedir que uma lista inicial de exceções cresça.

**Referências na revisão inicial** — [IAgentRuntime](../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/IAgentRuntime.cs) · [AgentArchitectureTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentArchitectureTests.cs) · [ApplicationLanguage](../../../src/EsilvaSoft.KapibaraStudio.Core/ApplicationLanguage.cs) · [UnitSystemBoundaryIntegrationTests](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/UnitSystemBoundaryIntegrationTests.cs).
