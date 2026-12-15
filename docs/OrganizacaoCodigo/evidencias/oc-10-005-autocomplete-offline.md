# OC-10-005 — Fronteira do autocomplete tradicional

[Ficha](../tasks/fase-10/OC-10-005-separar-autocomplete-deterministico.md) · [Fase 10](../09-Fases/fase-10.md)

**Ambiente** Windows, SDK .NET 10.0.405, 14/12/2026. Revisão base `2f00200` com os lotes anteriores no workspace.

| Responsável | Entradas e saída | Consumidor e risco |
| --- | --- | --- |
| `MqlAutocompleteService` e construtores de schema | Recebem documentos já obtidos e produzem caminhos ou schema BSON. | Os consumidores do Editor recebem um catálogo de campos. A fachada delega a inferência e não inicia I/O. |
| Serviços e ranking em Autocomplete.Core | Recebem contexto, caret, catálogo e sinais locais. Produzem candidatos ou se abstêm quando a continuação é ambígua. | O editor consome a lista tradicional. A ordenação e os limites ficam junto às regras do catálogo. |
| Controlador de autocomplete no Desktop | Usa o snapshot do editor e resultados lexical ou tradicional sem solicitar carga do modelo. | Digitação, colagem e navegação preservam a fonte determinística, inclusive quando há modelo pronto. |
| Prévia explícita de IA | O comando explícito usa a preferência de IA e a política do contexto. | O editor oferece a prévia somente após a ação. Contexto sensível e preferência desativada voltam ao fluxo tradicional. |

Os mesmos 39 unitários passaram antes e depois dos recortes vizinhos. Mais 13 provas de ranking aprovaram a ordenação de múltiplos candidatos. Três testes Headless do editor verificaram opção desativada, contexto sensível e a prioridade da prévia explícita em relação a um gatilho automático pendente. A seleção compartilhada com as fichas vizinhas aprovou 18 integrações.

O teste de autocomplete tradicional funciona sem modelo e sem conexão. A aceitação da sugestão conserva a unidade de desfazer. Sol e Astra conferiram a separação existente, preservada pela seleção explícita da fonte. A avaliação de desempenho e qualidade de modelos pertence ao KapiLab e ao processo manual do projeto. [Fachada](../../../src/EsilvaSoft.KapibaraStudio.Application/MqlAutocompleteService.cs) · [Prova sem modelo](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/Language/Completion/TraditionalPreemptiveCompletionTests.cs)

**Rastreabilidade local** `oc-10-005-unit.trx`, `oc-10-005-repeat-unit.trx`, `oc-10-005-ranking.trx`, `oc-10-005-editor.trx` e `oc-10-003-004-005-integration.trx` em `tmp/oc10-validation`.
