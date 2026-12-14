# Arestas permitidas e proibidas

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-01-002](../tasks/fase-01/OC-01-002-definir-regras-de-referencia.md) · [OC-02-006](../tasks/fase-02/OC-02-006-criar-guarda-de-dependencias.md)

Core permanece livre de UI. Contratos podem consumir BCL, valores estáveis de Core e outra abstração comprovadamente necessária e acíclica. Rejeitar Application concreta, drivers, Avalonia, LiteDB, ONNX e SDKs de provider nos contratos. Manter BSON tipado nos adaptadores e contratos equivalentes sem conversão destrutiva para texto comum.

Verificar a solução por configuração e percorrer todas as referências transitivas com trilha dos ancestrais. Reportar o caminho completo de um ciclo. Testar ainda tipos base, argumentos genéricos e atributos públicos. Uma referência não usada pode desaparecer do assembly, por isso comparar também os projetos.

**Referências na revisão inicial** — [IAutocompleteService](../../../src/EsilvaSoft.KapibaraStudio.Application/IAutocompleteService.cs) · [AutocompleteArchitectureTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AutocompleteArchitectureTests.cs) · [IAgentRuntime](../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/IAgentRuntime.cs) · [AgentArchitectureTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentArchitectureTests.cs).
