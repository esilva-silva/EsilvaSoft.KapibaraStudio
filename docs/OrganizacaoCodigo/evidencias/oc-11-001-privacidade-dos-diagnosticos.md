# OC-11-001 — Privacidade dos diagnósticos e do contexto

[Ficha](../tasks/fase-11/OC-11-001-auditar-privacidade-ponta-a-ponta.md) · [Riscos de segurança](../01-Diagnostico/riscos-seguranca.md)

**Ambiente** Windows, SDK .NET 10.0.405, 14/12/2026. Base `2f00200` com os lotes anteriores no workspace. Entradas inventadas, conexões e serviços em memória.

## Lacuna observada e correção

O diagnóstico de uma execução humana capturada poderia perder o delimitador necessário para identificar um segredo quando o texto fosse limitado antes da sanitização. Uma substituição mais longa também podia fazer o texto retornado ultrapassar o teto de 16.000 bytes. A primeira execução teve 61 aprovações e duas falhas esperadas, uma para cada cenário. A correção aplica o filtro compartilhado ao texto capturado completo e limita a saída sanitizada por pontos de código Unicode, contado em bytes UTF-8. O sinal de truncamento continua indicando que a entrada ou a saída cruzou o teto. Falhas do filtro continuam recusando o envio. [Leitor de capturas](../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/AgentToolSnapshotReader.cs) · [Fixture](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentQuerySnapshotToolTests.cs)

| Destino sintético | Controle exercitado |
| --- | --- |
| Resposta de diagnóstico com autorização explícita | Acompanha o código de erro e o texto permitido. Remove credenciais e respeita o limite UTF-8 sem partir caracteres. A coleta usa apenas a execução humana já capturada. |
| Contexto serializado e auditoria | Os campos tratados como diagnóstico, documento e credencial ficam fora da captura serializada e dos eventos de intenção e resultado. |
| Prompt local com anexo aprovado | O trecho autorizado entra no prompt após sanitização. Capturas de documentos e diagnósticos permanecem fora dessa rota. O descritor não contém o conteúdo do anexo. |
| Logs do runtime e snapshot da sessão | A composição Headless injeta um runtime de teste e inspeciona o listener em memória e o snapshot. [Fixture de integração](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/LocalAgentComposedRuntimeTests.cs) |

A severidade é alta porque a fronteira do diagnóstico pode encaminhar texto ao provider depois do consentimento. A correção conserva a autorização, a auditoria, a apresentação, os resultados BSON e a conexão já capturada. O filtro cobre os padrões reconhecidos e a autorização segue sendo indispensável para qualquer conteúdo originado do MongoDB.

## Resultado

Build Windows sem avisos ou erros, 79 unitários e três integrações aprovadas. Os dois casos de regressão passaram após a correção. As integrações incluíram a captura da execução por aba e a separação entre o diagnóstico nativo sintético, o contexto e os logs. Sol conferiu o caminho de recusa por timeout no código. A validação cobre os formatos e os marcadores exercitados e não executa autenticação ou persistência em sistemas externos.

No Ubuntu WSL, restore travado e build sem avisos ou erros passaram em cópia isolada. A seleção acumulada desta ficha, da [OC-11-002](oc-11-002-arquivos-e-processos.md) e da [OC-11-003](oc-11-003-descarte-concorrente.md) aprovou 123 unitários, 18 integrações e 40 testes de infraestrutura de agentes. Registro em `tmp/oc-linux-sdk-10.0.405/oc-11-focused.log`.

**Rastreabilidade local** `tmp/oc11-validation/oc-11-001-before.trx`, `oc-11-001-after-unit.trx` e `oc-11-001-after-integration.trx`.
