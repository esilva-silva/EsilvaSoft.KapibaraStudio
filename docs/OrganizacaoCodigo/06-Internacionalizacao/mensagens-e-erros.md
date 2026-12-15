# Reapresentar mensagens sem alterar dados

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-06-008](../tasks/fase-06/OC-06-008-revisar-erros-de-aplicacao.md) · [OC-09-005](../tasks/fase-09/OC-09-005-traduzir-mensagens-de-operacao.md)

Transportar motivo estável, argumentos tipados e detalhe seguro separados. Mapear o motivo para chave na apresentação. Reter os argumentos enquanto a mensagem for visível para reformatar após troca de idioma. Tratar o texto legado por ResolveOperationText até concluir migração.

Exibir código de agente local como complemento a explicação legível nos quatro idiomas. Conteúdo BSON, nome de coleção, scripts e mensagem de serviço não são chaves de tradução. Não incluir credencial em argumento.

Na conclusão de execução da aba, a barra usa `WorkspaceOperationCompletionText` para reapresentar a chave de estado e os argumentos já capturados. Preserve a descrição original do registro. Nas janelas abertas, notifique os bindings de apresentação ao mudar `Language`, mantendo as mesmas seleções e modelos. Quando um texto tem substituição para valor ausente, traduza somente a substituição e preserve o dado técnico recebido. [Prova das três superfícies](../evidencias/oc-09-005-mensagens-de-operacao.md)

**Referências na revisão inicial** — [OperationErrorMessages](../../../src/EsilvaSoft.KapibaraStudio.Application/OperationErrorMessages.cs) · [WorkspaceBehaviorTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/WorkspaceBehaviorTests.cs) · [LocalizationUiTests](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/LocalizationUiTests.cs).
