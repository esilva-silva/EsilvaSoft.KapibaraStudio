# OC-08-007 — Superfície do agente na janela mínima

[Ficha](../tasks/fase-08/OC-08-007-validar-layout-responsivo.md) · [Fase 08](../09-Fases/fase-08.md)

**Ambiente** Windows, SDK .NET 10.0.405, 14/12/2026. Revisão base `2f00200` com os lotes anteriores no workspace.

| Cenário | Prova |
| --- | --- |
| Janela de 960×620, editor configurado com fonte 20 e agente aberto | O painel usa a superfície própria prevista para a largura mínima. O compositor recebe foco e apresenta três linhas de texto sintético. |
| Temas claro e escuro, cada um a 100%, 150% e 200% | O teste verifica a visibilidade efetiva de Enviar, Anexar e Configurar e seus limites dentro da área cliente. Nos seis PNGs, essas ações, Permissões, Uso, Detalhes do contexto e Voltar ao editor aparecem legíveis e sem corte. O rodapé de estado fica visível. |
| F6 após a matriz | A superfície do agente fecha, o foco volta à área de texto da aba e a configuração de fonte 20 permanece. |

O build final passou com zero avisos ou erros e a seleção aprovou 11 testes. A primeira compilação do teste novo apontou CA1861. A matriz fixa de nomes de controles passou a ser reutilizada pela fixture, que compilou com o analisador ativo. Sol revisou as asserções e Terra inspecionou os seis PNGs. A coordenação conferiu diretamente as amostras clara a 100% e escura a 150%.

O nó de perfil com rótulo longo ainda aparece cortado na lateral, como na caracterização anterior. A informação de contexto muda de tamanho pendente para a contagem após o cálculo assíncrono, com ambos os estados visíveis. O teste não envia o texto do compositor e verifica F6 após a última escala. DPI, foco do desktop nativo, IME e leitor de tela têm validação própria. [Composição da janela](oc-08-001-composicao-e-foco.md) · [Fixture](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/AgentChatHostUiTests.cs)

**Rastreabilidade local** `tmp/oc07-validation/oc-08-007-rendering.trx` e `oc-08-007-final-build.log` na mesma pasta. PNGs `agent-minimum-font20-{Light,Dark}-{1,1.5,2}.png` em `kapibara-ui-validation/ui-evidence/render-de2b9aef96164f04a8ecfca43288f9ad`.

## Fechamento da fase 08

O restore bloqueado e o build da solução passaram no Windows e em um snapshot independente no Ubuntu WSL, com SDK .NET 10.0.405 e zero avisos ou erros no build.

| Seleção | Windows | Ubuntu WSL |
| --- | ---: | ---: |
| UnitTests | 4.082 aprovados, 20 ignorados | 4.082 aprovados, 20 ignorados |
| Infrastructure.Agents.Tests | 403 aprovados | 403 aprovados |
| Guardas e integrações de interface selecionadas | 39 aprovados | 39 aprovados |

As integrações incluem workspace, painel do agente, Preferências, editor de perfil, localização do workspace e guardas de arquitetura. Os testes usam cenários sintéticos e Headless. A seleção excluiu as categorias de modelos e MongoDB reais.

**Rastreabilidade do lote** `oc-08-final-build.log` e `oc-08-final-*.trx` em `tmp/oc07-validation`. Saída Linux em `tmp/oc-linux-sdk-10.0.405/oc-08-final.log`.
