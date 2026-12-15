# Como acrescentar outro idioma

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-09-007](../tasks/fase-09/OC-09-007-ensaiar-inclusao-de-idioma.md)

1. Registre o código canônico e o nome nativo em `ApplicationLanguages.All`. Preserve `DefaultCode` em pt-BR e `FallbackCode` em en. O seletor de Preferências e o da janela principal usam essa lista.
2. Copie a estrutura dos seis [catálogos](catalogos-de-traducao.md) para `Localization/<código>/` e traduza os valores. Preserve chaves, parâmetros, exemplos técnicos e os marcadores de marca. A inclusão de um idioma reaproveita o índice `key-order.json`. Acrescente uma entrada ao índice quando acrescentar uma chave aos catálogos.
3. Adicione o glob do idioma ao projeto Desktop com `WithCulture="false"` e nome lógico `EsilvaSoft.KapibaraStudio.Desktop.Localization.<código>.%(Filename)%(Extension)`. Confira a presença dos seis nomes no manifesto do pacote publicado. Um novo idioma acrescenta seis recursos ao manifesto.
4. Valide a paridade de chaves diretas e índices de formatação com os testes NUnit de localização. Confira escolha, normalização e persistência em Preferências. Abra uma nova instância do workspace e verifique o idioma salvo, os rascunhos e os identificadores técnicos.
5. Teste a troca com uma janela aberta. Confira nomes acessíveis, textos extensos e atalhos. Inspecione os PNGs nos temas, tamanhos e escalas da matriz e registre quais jornadas foram verificadas em desktop nativo. Submeta os textos a revisão linguística antes de disponibilizar a opção.

O ensaio da OC-09-007 usou a cultura `qaa` em uma cópia descartável da solução. Seis catálogos com textos sintéticos marcados exercitaram o carregador real. A chave `newTab` omitida somente no catálogo de ensaio permitiu verificar o fallback para inglês. O produto mantém os quatro idiomas em seus catálogos publicados. [Ensaio e resultados](../evidencias/oc-09-007-quinta-cultura-isolada.md)

**Referências na revisão inicial** — [ApplicationLanguages](../../../src/EsilvaSoft.KapibaraStudio.Core/ApplicationLanguages.cs) · [ApplicationLanguageTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/ApplicationLanguageTests.cs).
