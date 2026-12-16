# Validação e evidências

## Dew 1.2 em notebooks · 14/12/2026

O pacote original `e01e693217e374027bdf911bd6a716409408ca71` passou em CPU com resposta curta e com chamada de ferramenta e resultado sintético. A medição local usou Ryzen 9 7900, Windows, ONNX Runtime GenAI 0.18.0 e uma pergunta curta repetida, com teto de 4.096 tokens. Os resultados não estimam a velocidade do i7-1355U.

| Threads | Mediana de três gerações (tokens/s) | Pico privado amostrado (MiB) |
| --- | ---: | ---: |
| 2 | 25,02 | 531 |
| 4 | 36,65 | 520 |
| 6 | 42,56 | 537 |
| 8 | 41,94 | 524 |
| 10 | 42,88 | 529 |
| Automático | 46,30 | 524 |

Em outro processo, 30 gerações em CPU automática terminaram com carga de 1.060 ms, primeiro token em 97 ms na primeira geração e 106 ms na última, memória privada de 504 para 516 MiB e pico amostrado de 541 MiB. Este ensaio não preenche a janela nem simula 30 chamadas de ferramentas.

As Radeon RX 7800 XT e Radeon integrada foram enumeradas separadamente. A criação nativa da sessão DirectML ficou sem resposta. O agente automático concluiu a pergunta em 34 s com o limite de espera de 30 s. O registro confirmou CPU, 4.096 tokens e motivo `dewFailure`. O limite interrompe a espera, mas não pode cancelar a chamada nativa. Enquanto ela estiver pendente, o Studio impede outra carga DirectML do Dew. O modo automático pode recorrer à CPU e o manual informa falha. Uma sessão concluída tardiamente é descartada.

Continuam pendentes as medições de VRAM dedicada, RAM compartilhada, captura de grafo e buffers KV em GPU. Repetir o [procedimento do Dew](contratos/kapicoder.md#medição-local) na MX550, na Iris Xe e no i7-1355U antes de homologar o notebook.

## Regra de aceite

Implementação e validação são dimensões distintas. Um requisito só fecha quando seus critérios aplicáveis têm evidência proporcional. Headless prova renderização/fluxo testado, não MongoDB real, modelo real, leitor de tela ou diálogo nativo. Ignorado, ambiente ausente e reexecução isolada não são aprovação integral.

Registrar: ID MVP e entrega da fase, commit/snapshot e alterações locais relevantes, data, SO/RID, versões do servidor/runtime/CLI/modelo/pacote quando aplicáveis, fixture, comando/procedimento, esperado, observado, resultado (aprovado/pendente/falhou/não aplicável justificado), artefatos sanitizados e limites. Não guardar credenciais/payloads sensíveis na evidência.

## MVP-013 — seletor local no painel (14/12/2026)

Base `ce7a7f6` com alterações locais de MVP-D20 em Windows x64, SDK .NET 10.0.405. Restore travado e build Release com `-p:UsedAvaloniaProducts=` aprovados. A instância aberta bloqueou a saída Debug. Em Release, `dotnet test` com `--no-build --no-restore` registrou 3.937 testes unitários aprovados e 20 ignorados. Após os ajustes finais do seletor, 90 testes de integração selecionados passaram, incluindo as guardas de fronteira e de acesso ao hub. Relatórios locais em TestResults, `picker-unit.trx` e `picker-final.trx`.

- `AgentLocalPickerTests` validou a troca, o bloqueio durante envio e gravação, a continuidade da conversa com runtime simulado, a recuperação após falha e a reabertura com LiteDB temporário. Nos PNGs `local-picker-*.png` em ui-evidence, foram inspecionados pt-BR a 100% nas larguras 320 e 560 em escuro e 380 em claro, além de 320 em escuro em inglês a 150%, espanhol a 200% e chinês a 100%. A variante Nano ficou distinguível. Em inglês a 150%, a precisão abrevia com reticências. O aviso de histórico indisponível pertence à simulação sem repositório de conversas.
- Em execuções explícitas locais, `InstalledPackagesAreRoutedByFolderWithoutLoadingWeights` confirmou a pasta efetiva dos quatro pacotes instalados. Separadamente, `RealAgentModelAnswersATurnWithoutTools` com `KAPI_AGENT_MODEL` apontando para cada pacote concluiu um turno offline com Nano e Lite DirectML INT4, Agent e Agent B DirectML FP16. Sem downloads. Esses ensaios não cobrem a troca entre gerações reais na mesma conversa, ferramentas com MongoDB, Linux ou leitor de tela.

## Camadas

| Camada | Deve provar |
| --- | --- |
| Contratos/unitários | Limites, BSON, permissões, respostas obsoletas, erro e cancelamento por origem. |
| Integração local | DI/owner LiteDB, arquivos reais, migração, falha, concorrência, recuperação e processo quando necessário. |
| Renderização | PNGs reais inspecionados conforme design system, manifestando combinações e limitações. |
| Serviços/modelos reais | MongoDB descartável e runtime/modelo oficial: comportamento, permissões e qualidade no ambiente declarado. |
| Desktop nativo | Windows/Linux gráficos, teclado/IME, foco, leitor de tela, clipboard e diálogos. |
| Distribuição | Artefato por RID, instalar/atualizar/reabrir, falha/recuperação, dados preservados e licenças. |

## Comandos e política

```powershell
dotnet restore EsilvaSoft.KapibaraStudio.slnx --locked-mode
dotnet build EsilvaSoft.KapibaraStudio.slnx --no-restore
dotnet test EsilvaSoft.KapibaraStudio.slnx --no-build --no-restore
```

Em isolamento que bloqueie telemetria de build Avalonia, registrar uso de `-p:UsedAvaloniaProducts=`; analisadores/testes continuam ativos.

CI Windows/Linux, inclusive reutilizado pela release, roda somente UnitTests e Infrastructure.Agents.Tests. IntegrationTests e guardas estáticas de UnitSystemBoundaryIntegrationTests são validação manual antes de push/release.

CI nunca baixa/carrega modelos. Testes de Hub/pesos reais são Explicit e Category("LocalModelIntegration"), excluídos do CI; demais usam HttpMessageHandler falso. Executar localmente a guarda RealModelHubAccessIsConfinedToExplicitLocalModelTests do projeto IntegrationTests.

Benchmarks e latência/alocação são ferramentas manuais, nunca CI/release; ferramentas Benchmarks exigem EnableBenchmarkTests=true local. Definir CPU/pacote e orçamento antes de medir IA; registrar amostra, qualidade, tempo, memória, cancelamento e liberação sem extrapolar hardware.

Perfis DirectML do agente ([MVP-D18](08-decisoes-vigentes.md)): testes unitários cobrem a tabela de limites, o seletor e a cadeia de recuo. Também cobrem o casamento DXGI por LUID com enumeração falsa, a leitura do bloco `profile` do pacote, o limite de bytes do resultado de tool no formato dos dados de treino, a descarga ociosa e por pressão com concorrência, e as preferências. A renderização tem PNGs Headless da escolha de perfil nos dois temas. Nada disso substitui orçamento DXGI real, pacotes publicados nem homologação em GPU de 2, 6 e 16 GB.

## Preferências unificadas em 13 e 14/12/2026

MVP-011 a MVP-014, F05-T04 e [MVP-D19](08-decisoes-vigentes.md). Checkout `10e6d21` com alterações locais de Preferências, Windows 10.0.26300, SDK 10.0.405 e runtime 10.0.16. Restore bloqueado por versão e build com `-p:UsedAvaloniaProducts=`. Testes Avalonia Headless com provedores e modelos simulados, sessões em diretórios temporários e nenhuma instalação de pesos.

- A execução focada `preferences.trx` passou nos 43 casos selecionados. Incluiu busca sem abrir o chat nem acessar credenciais, permissões do provedor selecionado, retorno do foco à engrenagem, manutenção da conversa e da rolagem, falha de gravação, Salvar/Descartar/Cancelar e cancelamento do download pela barra após fechar. Incluiu também as guardas de `UnitSystemBoundaryIntegrationTests` e `RealModelHubAccessIsConfinedToExplicitLocalModelTests`.
- `PreferencesWindowTests` exercitou as oito páginas nos temas claro e escuro, em pt-BR, en, es e zh-CN. As áreas de referência foram 960 × 620, 1366 × 768 e 1920 × 1080, com escalas de 100%, 150% e 200%. A modal respeitou o limite de 1120 × 760 e a margem da proprietária. Foram gerados 100 PNGs `prefs-*.png` em `ui-evidence/render-*` na saída de IntegrationTests. A matriz completa de capturas é de Aparência e rascunhos. As demais páginas têm capturas em pt-BR, nos dois temas e nas duas menores áreas de referência a 100%.
- A inspeção das miniaturas e de amostras em tamanho real mostrou rótulos quebrando na lateral menor, prévias de identificadores em uma ou duas colunas e rodapé acessível. O aviso de gravação anterior ao teste do modelo foi levado ao rodapé. A orientação sobre instalação de pacote foi reposicionada em Modelos de IA.
- Na primeira execução da solução, `ADocumentOfANewerFormatIsIsolatedInsteadOfDowngraded` falhou na limpeza do diretório temporário por bloqueio de `WORKSPACE-LOG.DB.tmp`. O caso passou na execução focada. Não houve alteração no repositório LiteDB nem no teste.
- A repetição da solução em 13/12 (`preferences-final.trx` por projeto) terminou sem falhas. O resumo do `dotnet test` registrou 3.936 aprovados e 20 ignorados em UnitTests, 403 aprovados em Infrastructure.Agents.Tests e 1.211 aprovados e 20 ignorados em IntegrationTests. Testes explícitos com serviços ou modelos reais ficaram fora do recorte.
- Após a revisão dos textos de Hardware e Modelos, o build passou sem avisos ou erros. Em 14/12 os 44 testes focados passaram (`preferences-reviewed.trx`), incluindo o caso novo de persistência de tema, idioma e fonte ao descartar alterações de IA. Foram reinspecionadas capturas das duas páginas revisadas.

Continuam pendentes os ensaios nativos de teclado, leitor de tela e seletores de pasta em Windows/Linux. Essas capturas não comprovam autenticação, inferência, GPU ou MongoDB reais.

## Permissões do agente e disponibilidade de ferramentas · 16/12/2026

[MVP-D23](08-decisoes-vigentes.md). Windows 10.0.26300, build da solução sem avisos nem erros. Os testes usam Avalonia Headless com repositórios simulados e nenhum modelo ou provedor real.

- UnitTests (4.135 aprovados e 20 ignorados) incluem a política sem pasta para propostas por `path` e a correção única do agente local para `NoWorkspace` e `NotFound`. Infrastructure.Agents.Tests teve 404 aprovados.
- Em IntegrationTests, `AgentPermissionsResidualUiTests`, `LiveMessageLocalizationUiTests` e `PreferencesWindowTests` passaram (29 casos), assim como os filtros de chat, agente local, propostas e localização (121 casos). Os casos novos cobrem a disponibilidade para IA local sem pasta e para Claude com ferramentas nativas e sem consentimento, além do status sem bloqueio para a IA local.
- `SectionedPermissionsWindowRendersEverySectionInBothThemes` gerou PNGs `agent-permissions-sections-*` de todas as seções para IA local e Claude, em pt-BR e en, nos temas claro e escuro, em 960 × 720 e 520 × 500. As amostras inspecionadas mostraram rótulos inteiros na lateral estreita, rodapé com status acima das ações e estados ✓/× com texto. O caso também verifica que nenhum texto com quebra excede a própria área.

- A suíte completa de IntegrationTests, executada dentro de uma sessão do Claude Code, teve 1.258 aprovados, 20 ignorados e 2 falhas. A guarda `ManualTypeLayoutMatchesTheVersionedDebt` acusou dois tipos no mesmo arquivo. Os tipos foram separados, e a guarda e os testes de permissões passaram na repetição. `ClaudeCodePlanTests.AttachmentsCountTowardsTheInputLimitAndFailTypedWithoutAnyProcess` falhou com `ClaudeCodeUnavailableException`: o provedor detectou no ambiente do processo uma variável que muda a autenticação ou o destino do Claude Code, e esse bloqueio é intencional. O código do provedor Claude não foi alterado. O caso precisa ser repetido fora de uma sessão do Claude Code.

Continuam pendentes o ensaio nativo de teclado e leitor de tela e um turno real do agente local com a pasta aberta.

## Baseline e regressões

Não copiar contagens históricas como resultado do checkout. Reusar testes existentes e adicionar casos significativos de comportamento/falha quando necessários. Não ajustar asserções/goldens para esconder regressões.

A intermitência LiteDB histórica precisa diagnóstico causal ou evidência equivalente antes do fechamento do cenário; sucesso serial não prova estabilidade concorrente. Aceites funcionais já dados permanecem válidos no seu alcance.

Matriz operacional: requisitos em [02](02-requisitos-e-estado.md), entregas em [fases](fases/README.md) e resultados anteriores na [baseline consolidada](09-baseline-de-validacao.md). A tabela de camadas e o registro obrigatório acima definem a validação sem depender da matriz/checklist removidos; a consolidação não declara reexecução.
