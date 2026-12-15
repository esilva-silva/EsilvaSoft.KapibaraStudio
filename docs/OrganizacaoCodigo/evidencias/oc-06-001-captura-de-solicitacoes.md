# OC-06-001 — Captura de solicitações

[Ficha](../tasks/fase-06/OC-06-001-extrair-preparacao-de-solicitacoes.md) · [Fase 06](../09-Fases/fase-06.md)

**Ambiente** Windows, SDK .NET 10.0.405, 14/12/2026. Revisão base `2f00200` com os lotes anteriores da reorganização no workspace.

## Caracterização

Na abertura da ficha, a captura de perfil, destino, texto efetivo e opções ocorria em `WorkspaceTabViewModel.ExecuteAsync`. `ApplicationOperationService.Begin` publica `Changed` de forma síncrona. A captura precisa terminar antes dessa publicação. Uma mudança reentrante pode alterar o perfil e a consulta sem suspender a execução atual. [WorkspaceTabViewModel](../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/WorkspaceTabViewModel.cs) · [ApplicationOperationService](../../../src/EsilvaSoft.KapibaraStudio.Application/ApplicationOperationService.cs)

No Windows, a prova inicial aprovou 20 casos de `WorkspaceBehaviorTests`, `ConsoleWorkspaceTests` e `MongoWorkspaceQueryTests`. Sol acrescentou dois testes à mesma seleção e repetiu o build com zero avisos e erros. Antes de alterar a implementação, os 22 casos passaram.

| Prova | Comportamento observado antes da extração |
| --- | --- |
| Mutação síncrona em `Operations.Changed` | A porta recebe o perfil, banco, coleção, texto selecionado e opções originais. A decisão de gravar histórico também já havia sido capturada. |
| Duas abas com conclusão B→A | As solicitações conservam destino e opções. Cada aba recebe seu próprio resultado e histórico, com a origem capturada para a execução. |

As provas usam perfis sintéticos e o dublê já adotado pela fixture. [WorkspaceBehaviorTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/WorkspaceBehaviorTests.cs)

## Extração e validação

`WorkspaceTabExecutionRequest` prepara os contratos imutáveis de consulta e Console, a política de UUID e a decisão de histórico. A aba faz a captura antes de `Operations.Begin` e continua a executar, cancelar e publicar. A normalização dos cinco campos opcionais de texto recebe um `MongoQuery`, converte valores em branco em `null` e preserva os valores preenchidos. Execução, recuperação de rascunho e salvamento de consulta compartilham essa regra. `ExecuteAsync` passou de 97 para 94 linhas físicas e o tipo extraído ocupa 27 linhas. [WorkspaceTabExecutionRequest](../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/WorkspaceTabExecutionRequest.cs)

O build unitário passou com zero avisos e erros. Os mesmos 22 casos passaram após a extração, assim como 39 casos adjacentes de histórico, consultas salvas, resultados, aprendizado de schema e Explorer.

Astra revisou a ordem das leituras, os limites exclusivos do Console, as opções brutas de rascunhos antes dos ajustes, o uso do texto integral ao salvar consultas e o token de cada execução. A revisão conferiu que a aba conserva a identidade do resultado. A cobertura nova prova a mutação em um primeiro `Changed` e a conclusão inversa de duas abas. Uma segunda execução iniciada reentrando no mesmo `Changed`, antes de `IsRunning`, é uma condição preexistente fora desses dois cenários.

O build Windows da solução passou com zero avisos e erros. Passaram oito testes de recuperação de rascunhos e 20 integrações focadas de organização, origem das consultas e renderização. A inspeção do PNG Headless escuro a 960×620 confirmou destino fixo da aba, editor e painel JSON no fluxo da fixture.

**Rastreabilidade local** oc-06-001-characterization-before.trx, oc-06-001-characterization-after.trx, oc-06-001-adjacent-after.trx, oc-06-001-legacy-drafts.trx, oc-06-001-integration.trx e oc-06-001-solution-build.log em `tmp/oc06-preparacao`. Os artefatos locais de execução não entram no Git.
