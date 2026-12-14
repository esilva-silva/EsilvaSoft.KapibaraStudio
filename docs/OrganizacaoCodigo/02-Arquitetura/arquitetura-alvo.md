# Fluxo desejado de dependências

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-01-001](../tasks/fase-01/OC-01-001-delimitar-contextos.md) · [OC-01-002](../tasks/fase-01/OC-01-002-definir-regras-de-referencia.md)

Para um caso de uso, a apresentação dispara um comando, Application valida o contexto, uma porta descreve a operação e o adaptador executa o efeito. O retorno carrega a identidade da solicitação até a aba. Só a raiz conhece os tipos concretos necessários à composição.

No build, Application → Contexto.Abstractions ← Adaptador. Abstractions → Core quando precisar de valores estáveis. Em execução, DI conecta a porta ao adaptador. Separar as duas perspectivas evita criar uma referência de retorno para obter serviços.

**Referências na revisão inicial** — [WorkspaceService](../../../src/EsilvaSoft.KapibaraStudio.Application/WorkspaceService.cs) · [WorkspaceBehaviorTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/WorkspaceBehaviorTests.cs) · [IAutocompleteService](../../../src/EsilvaSoft.KapibaraStudio.Application/IAutocompleteService.cs) · [AutocompleteArchitectureTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AutocompleteArchitectureTests.cs).
