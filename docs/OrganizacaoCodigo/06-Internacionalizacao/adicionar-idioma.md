# Como acrescentar outro idioma

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-09-007](../tasks/fase-09/OC-09-007-ensaiar-inclusao-de-idioma.md)

1. Registrar o código canônico e o nome nativo em ApplicationLanguages.All. Manter DefaultCode e FallbackCode atuais.
2. Copiar a estrutura dos seis [catálogos](catalogos-de-traducao.md) e traduzir valores, preservando chaves e parâmetros.
3. Incluir recursos no assembly e conferir enumeração do pacote. Testar normalização, preferência salva e retorno ao reiniciar.
4. Comparar paridade antes do fallback e alternar com uma sessão em andamento. Testar formatação e nomes acessíveis.
5. Inspecionar PNGs e solicitar revisão linguística das traduções. Registrar evidência antes de disponibilizar a opção.

O ensaio de OC-09-007 usa uma cultura de teste isolada. A proposta mantém os quatro idiomas em produção.

**Referências na revisão inicial** — [ApplicationLanguages](../../../src/EsilvaSoft.KapibaraStudio.Core/ApplicationLanguage.cs) · [ApplicationLanguageTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/ApplicationLanguageTests.cs).
