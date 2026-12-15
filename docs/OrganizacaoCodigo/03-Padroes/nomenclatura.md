# Nomes em inglês e intenção explícita

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-01-005](../tasks/fase-01/OC-01-005-definir-convencoes-de-tipos.md) · [OC-03-004](../tasks/fase-03/OC-03-004-extrair-tipos.md)

Usar PascalCase para tipos e membros públicos, camelCase para parâmetros e o padrão local de campos privados. Interfaces usam I. Operações assíncronas seguem Async quando compatível com o contrato. Preferir BeginStaging, Commit e GetStagedUpdate a Process ou Handle sem contexto.

Identificadores técnicos ficam em inglês e textos apresentados vêm do catálogo. Preservar nomes de parâmetros públicos usados por argumentos nomeados, campos serializados, chaves de recursos e nomes de comandos gerados. Em Linux validar caixa dos caminhos.

**Referências na revisão inicial** — [ApplicationLanguages](../../../src/EsilvaSoft.KapibaraStudio.Core/ApplicationLanguages.cs) · [ApplicationLanguageTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/ApplicationLanguageTests.cs) · [IAppUpdateStaging](../../../src/Abstractions/EsilvaSoft.KapibaraStudio.Updates.Abstractions/IAppUpdateStaging.cs) · [AppUpdateStorageContractTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AppUpdateStorageContractTests.cs).
