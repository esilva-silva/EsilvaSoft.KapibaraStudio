# OC-10-003 — Falha de instalação e posse do runtime

[Ficha](../tasks/fase-10/OC-10-003-decompor-gestao-de-modelos.md) · [Fase 10](../09-Fases/fase-10.md)

**Ambiente** Windows, SDK .NET 10.0.405, 14/12/2026. Revisão base `2f00200` com os lotes anteriores no workspace.

## Caracterização

Um runtime sintético mantém uma geração emprestada. Enquanto ela aguarda a liberação do teste, uma instalação simulada recebe bytes cujo hash diverge. A instalação preserva o modelo carregado e deixa o destino e o arquivo temporário sem pacote incompleto. O desligamento solicita o cancelamento e aguarda a devolução do runtime. Só então ocorre o descarte único.

O build passou sem avisos ou erros e a seleção de gestão de modelos e porta de download aprovou 29 unitários. Os bytes chegam por um dublê de HTTP a um armazenamento em memória. O teste controla as duas etapas por barreiras. [Gestor](../../../src/EsilvaSoft.KapibaraStudio.Application/LocalAiModelService.cs) · [Fixture](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/LocalAiModelServiceTests.cs)

**Rastreabilidade local** `tmp/oc10-validation/oc-10-003-before.trx` e `oc-10-002-003-004-before-build.log` na mesma pasta.

## Extração e aceite

`LocalAiRuntimeLoad` possui o runtime pendente desde a fábrica, coordena a inicialização e descarta uma vez no caminho de falha. A fachada valida o pacote, atualiza estados e operação, publica seus diagnósticos e só então recebe a posse. A fila e o gate continuam na fachada. A revisão identificou que o localizador estava sendo lido antes da fábrica no primeiro recorte. A ordem final conserva a construção e o registro da posse antes de ler o localizador.

A fachada passou de 971 para 961 linhas físicas em comparação com a cópia da fase 09. O auxiliar tem 36 linhas e concentra inicialização e transferência. O build final passou sem avisos ou erros. Os 29 unitários passaram novamente, incluindo a instalação simulada que falha sem tocar o runtime emprestado. O lote compartilhou 18 integrações do editor e guardas. O descarte nativo e o consumo de GPU ficam fora dos testes com dublês. [Auxiliar](../../../src/EsilvaSoft.KapibaraStudio.Application/LocalAiRuntimeLoad.cs)

**Rastreabilidade posterior** `oc-10-003-004-005-after-build.log`, `oc-10-003-after.trx` e `oc-10-003-004-005-integration.trx` em `tmp/oc10-validation`.
