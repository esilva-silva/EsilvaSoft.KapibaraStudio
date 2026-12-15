# OC-06-008 — Erros retraduzíveis da aba

[Ficha](../tasks/fase-06/OC-06-008-revisar-erros-de-aplicacao.md) · [Fase 06](../09-Fases/fase-06.md)

**Ambiente** Windows, SDK .NET 10.0.405, 14/12/2026. Revisão base `2f00200` com os lotes anteriores no workspace.

## Caracterização

`OperationErrorMessages.Describe` classifica e resolve a mensagem no momento da falha. A aba recebia apenas a string já localizada. A troca de idioma mantinha a categoria da mensagem no idioma anterior mesmo quando o restante da interface mudava.

Os quatro casos acrescentados à suíte unitária confirmaram que Timeout e Cancelamento têm categorias distintas, o fallback preserva os textos existentes, os erros MongoDB ocultam os detalhes recebidos e as URIs sintéticas em erros não MongoDB passam pela máscara. Foram aprovados 27 casos antes da mudança.

No primeiro build da fixture Headless, a gravação PNG usava uma API obsoleta. A sobrecarga com opções do encoder corrigiu a compilação. A repetição passou com zero avisos e erros e reproduziu a falha esperada de localização. A consulta fictícia executou uma vez. O painel mostrou o timeout em pt-BR e manteve a mesma categoria ao trocar para en. O detalhe com URI já mascarada, o texto do editor e a origem da execução permaneceram estáveis.

[Classificação](../../../src/EsilvaSoft.KapibaraStudio.Application/OperationErrorMessages.cs) · [Prova Headless](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/WorkspaceLocalizationRenderingTests.cs)

**Rastreabilidade local** oc-06-008-before-build.log, oc-06-008-before-unit.trx e oc-06-008-before-integration.trx em `tmp/oc06-preparacao`.

## Extração e revisão

`OperationErrorDescription` conserva a chave da categoria e, quando aplicável, o detalhe limitado e com URIs MongoDB mascaradas. Exceções do driver mantêm apenas a categoria e um sufixo fixo localizado. A aba usa o descritor nas exceções da execução e, ao receber a troca de idioma, renderiza o painel sem consultar o banco ou escrever outro diagnóstico. A atribuição direta de `Errors` encerra o vínculo com a categoria anterior, inclusive quando o novo texto é idêntico. [Descritor](../../../src/EsilvaSoft.KapibaraStudio.Application/OperationErrorDescription.cs)

Terra conferiu o caminho do trace, a seleção de categorias, o mascaramento e a limpeza da descrição. As mensagens que o Console devolve como texto e os erros de outros comandos da aba continuam nas rotas de apresentação existentes. Para exceções que não vêm do driver, a proteção do detalhe tem o alcance da máscara de URIs e do limite de tamanho. A renderização usa apenas a causa já classificada e o detalhe permitido pelo fluxo anterior.

O build Windows da solução teve zero avisos e erros. As 21 integrações de localização e arquitetura passaram, incluindo a troca de pt-BR para en com uma única execução da consulta e a substituição pelo mesmo texto. A inspeção do PNG em inglês confirmou a categoria de timeout traduzida e a URI protegida. A descrição terminal da barra de operações e a seleção automática do driver no cabeçalho ainda apareciam em pt-BR. [OC-09-005](../tasks/fase-09/OC-09-005-traduzir-mensagens-de-operacao.md)

**Rastreabilidade local posterior** oc-06-008-solution-build.log e oc-06-008-after-integration.trx em `tmp/oc06-preparacao`. A captura inspecionada é `oc-06-008-query-error-en.png` na saída Headless de IntegrationTests.

O fechamento da fase 06 aprovou 4.033 unitários e 403 testes de infraestrutura de agentes tanto no Windows quanto no Ubuntu WSL. Cada execução da suíte unitária ignorou 20 casos conforme configuração. O snapshot Linux passou pelo restore bloqueado e build sem avisos ou erros, além de 43 integrações focadas em localização, preferências, arquitetura, LiteDB e renderização. O log local do snapshot está em `tmp/oc-linux-sdk-10.0.405/oc-06-final.log`.
