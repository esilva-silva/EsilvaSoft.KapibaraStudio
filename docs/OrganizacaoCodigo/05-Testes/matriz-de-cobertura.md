# Matriz de cobertura comportamental

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-00-005](../tasks/fase-00/OC-00-005-localizar-lacunas-de-testes.md) · [OC-12-002](../tasks/fase-12/OC-12-002-executar-regressao-nunit.md)

“Existente” indica arquivo identificado. “Pendente” indica execução sem resultado nesta revisão documental. “Ausente” designa prova específica da arquitetura futura ainda não implementada. “Validado” exige evidência datada com ambiente, contagem e resultado. Nenhuma linha recebeu esse estado nesta entrega.

| Contexto | Fixture existente | Execução | Critério a provar | Tarefa |
| --- | --- | --- | --- | --- |
| Updates | [AppUpdateStorageContractTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AppUpdateStorageContractTests.cs) | Pendente | Uma definição por tipo, mesma nulabilidade, valores de enum e IDisposable | [OC-03-004](../tasks/fase-03/OC-03-004-extrair-tipos.md) |
| Operations | [WorkspaceBehaviorTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/WorkspaceBehaviorTests.cs) | Pendente | Progresso, cancelamento e descarte continuam com o dono original sem expor ApplicationOperationService | [OC-04-001](../tasks/fase-04/OC-04-001-isolar-operacoes-acompanhadas.md) |
| Connections | [ConnectionProfileTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/ConnectionProfileTests.cs) | Pendente | Perfil compatível não transporta segredo novo para consumidores | [OC-04-002](../tasks/fase-04/OC-04-002-separar-contratos-de-conexoes.md) |
| Security | [SecretStoreContractsTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/SecretStoreContractsTests.cs) | Pendente | Ausência e falha continuam distinguíveis sem expor handles nativos | [OC-04-003](../tasks/fase-04/OC-04-003-separar-seguranca-e-segredos.md) |
| Workspace | [WorkspaceSessionPersistencePolicyTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/WorkspaceSessionPersistencePolicyTests.cs) | Pendente | Contrato preserva opt-outs e não aceita resultados nem credenciais como estado de sessão | [OC-04-004](../tasks/fase-04/OC-04-004-separar-contratos-de-sessao.md) |
| Persistence | [ImportCheckpointRecoveryTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/ImportCheckpointRecoveryTests.cs) | Pendente | Consumidor de recuperação independe de LiteDB e lê a versão anterior | [OC-04-005](../tasks/fase-04/OC-04-005-isolar-persistencia-compartilhada.md) |
| MongoDB | [MongoWorkspaceMutationValidationTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/MongoWorkspaceMutationValidationTests.cs) | Pendente | Contratos preservam BSON e validação de destino sem expor cliente concreto | [OC-04-006](../tasks/fase-04/OC-04-006-delimitar-portas-mongodb.md) |
| Console | [ConsoleWorkspaceTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/ConsoleWorkspaceTests.cs) | Pendente | Execuções humanas mantêm limites e não dependem do motor concreto | [OC-04-007](../tasks/fase-04/OC-04-007-delimitar-contratos-do-console.md) |
| Agents | [AgentToolRegistryTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentToolRegistryTests.cs) | Pendente | Ferramentas só recebem metadados permitidos ou capturas humanas autorizadas | [OC-10-001](../tasks/fase-10/OC-10-001-separar-catalogo-de-ferramentas.md) |
| LocalAi | [OnnxLocalModelRuntimeStreamingTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/OnnxLocalModelRuntimeStreamingTests.cs) | Pendente | Cancelamento interrompe publicação e libera sessão uma vez sem pesos reais | [OC-10-004](../tasks/fase-10/OC-10-004-proteger-inferencia-local.md) |
| Autocomplete | [MqlAutocompleteServiceTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/MqlAutocompleteServiceTests.cs) | Pendente | Fluxo tradicional continua offline e não dispara geração por conta própria | [OC-10-005](../tasks/fase-10/OC-10-005-separar-autocomplete-deterministico.md) |
| Localization | [ApplicationLanguageTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/ApplicationLanguageTests.cs) | Pendente | Idioma inicial pt-BR, normalização inválida para en e chave ausente gera marcador duplo | [OC-09-003](../tasks/fase-09/OC-09-003-extrair-resolucao-de-traducoes.md) |

| Prova específica | Estado | Motivo |
| --- | --- | --- |
| Grafo final das novas Abstractions | Ausente | Assemblies planejados |
| Conjunto de 24 recursos JSON | Ausente | Catálogo ainda em C# |
| Validação binária pós-extração | Ausente | Piloto pendente |

Revisar cada associação. Uma fixture análoga, por exemplo WorkspaceBehaviorTests para progresso, não dispensa casos diretos sobre o escopo.

**Referências na revisão inicial** — [IAgentProvider](../../../src/Abstractions/EsilvaSoft.KapibaraStudio.Agents.Abstractions/IAgentProvider.cs) · [AgentProviderContractTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentProviderContractTests.cs) · [IAppUpdateStorage](../../../src/Abstractions/EsilvaSoft.KapibaraStudio.Updates.Abstractions/IAppUpdateStorage.cs) · [AppUpdateStorageContractTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AppUpdateStorageContractTests.cs).
