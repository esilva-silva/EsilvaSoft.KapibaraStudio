# OC-10-001 — Catálogo de ferramentas por canal

[Ficha](../tasks/fase-10/OC-10-001-separar-catalogo-de-ferramentas.md) · [Fase 10](../09-Fases/fase-10.md)

**Ambiente** Windows, SDK .NET 10.0.405, 14/12/2026. Revisão base `2f00200` com os lotes anteriores no workspace.

## Matriz e aceite

O catálogo e os despachantes já foram separados na OC-05-009. Cinco novos casos conferiram os canais compartilhado, local, Copilot, Claude e fechado em todos os estágios de exposição. A matriz confirma os nomes permitidos e retirados, a ausência de schema fora do canal, a separação entre chamada em processo e canal de sessão, os identificadores dos schemas e as permissões. A descoberta ficou sem chamadas de metadados, criação de arquivos ou auditoria durante a prova.

| Risco | Controle verificado | Alcance da prova |
| --- | --- | --- |
| Alto. Ferramenta fora de seu canal ou estágio | A projeção publica somente os descritores e schemas esperados para aquele canal. | Cinco casos com provedores sintéticos, incluindo destinos alheios ao canal. |
| Alto. Rotas proibidas ou permissões ampliadas | Os nomes retirados ficam ausentes. Os resultados e diagnósticos exigem as permissões das capturas humanas. A única ferramenta marcada com risco de escrita é a criação autorizada de arquivo no workspace. | A matriz é de descoberta. Os casos existentes após aprovação verificam a recusa de rotas proibidas com dublês. |
| Médio. Incompatibilidade de schema | `get_indexes` mantém a versão 2. As demais ferramentas publicadas mantêm a versão 1, com os respectivos identificadores de entrada e saída. | Leitura e validação dos schemas sem invocação na matriz nova. |

O build passou com zero avisos ou erros. A seleção de catálogo, guardas, capturas humanas, índices, sessão, criação controlada de arquivo e quota aprovou 207 unitários. Astra e Sol conferiram a separação e a compatibilidade mantendo a implementação existente. A execução usou dublês locais. Autenticação e conexões reais têm provas próprias.

[Catálogo](../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/AgentToolCatalog.cs) · [Matriz](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentToolRegistryGateTests.cs) · [Contrato](../../MVP/contratos/tools-agentes.md)

**Rastreabilidade local** `tmp/oc10-validation/oc-10-001-build.log` e `oc-10-001-unit.trx` na mesma pasta.
