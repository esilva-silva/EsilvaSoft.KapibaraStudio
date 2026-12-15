# OC-07-007 — Confirmação e destino de mutações

[Ficha](../tasks/fase-07/OC-07-007-revisar-mutacoes-e-indices.md) · [Fase 07](../09-Fases/fase-07.md)

**Ambiente** Windows, SDK .NET 10.0.405, 14/12/2026. Revisão base `2f00200` com os lotes anteriores no workspace.

## Caracterização

| Fronteira | Risco e observação no código anterior | Prova sintética |
| --- | --- | --- |
| Preparação do driver | Perfil somente leitura, destino inválido ou confirmação de índice ausente ainda podiam provocar a leitura do ambiente. | Um ambiente contado e um pool recusante conferem a ordem dos controles. |
| Mutações destrutivas da janela | O comando podia reler uma coleção ou conteúdo diferente depois de aguardar a confirmação. Uma confirmação de visibilidade podia permanecer após trocar o alvo. | Dublês comparam prévia da coleção A e seleção B, além de comando sem confirmação humana. |
| Edição de documento no resultado | Desconectar durante a releitura podia deixar o caminho alcançar a substituição. | A aba é desconectada durante a espera e o adaptador registra eventual despacho. |
| Cancelamento e auditoria | Uma operação já enviada pode terminar ou cancelar sem promessa de rollback. A auditoria conserva alvo e estado sem incluir documento. | Os dois controles positivos de cancelamento posterior ao envio e auditoria passaram antes do recorte. |

A seleção inicial de mutações, índices e guardas de agentes aprovou 50 unitários. A seleção ampliada de 77 casos aprovou 57 e reproduziu as 20 regressões previstas. O build Windows não apresentou avisos nem erros. A prova usa somente perfis inventados, ambiente inerte e contadores de chamadas.

[Serviço de operações humanas](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure/MongoWorkspaceService.cs) · [Ferramentas permitidas para agentes](../../MVP/contratos/tools-agentes.md)

**Rastreabilidade local** oc-07-007-original-unit.trx, oc-07-007-before-unit.trx e oc-07-005-007-unit-build.log em `tmp/oc07-validation`.

## Correção e aceite

As mutações verificam perfil e pedido antes da preparação do ambiente. A confirmação destrutiva fica vinculada à janela proprietária e ao alvo e conteúdo capturados antes da espera. A troca de contexto invalida a revisão, inclusive quando a seleção volta à coleção original. Após reler o documento, o editor também revalida a continuidade do perfil da aba sem trocar a origem do resultado multiconexão.

O build Windows passou com zero avisos e erros. A seleção com as primeiras correções aprovou 79 unitários. As 22 integrações conjuntas passaram. O PNG Headless escuro a 960×620 confirmou editor, destino fixo e resultados do cenário sintético. As integrações e o PNG não exercitam diálogos nativos de confirmação.

A prova ampliada aprovou 90 casos e reproduziu uma falha adicional de auditoria. Um metadado sintético de TTL com um campo extra foi copiado integralmente para o resumo. O teste verifica que o campo inesperado deixa de aparecer e que o TTL numérico válido mantém a representação técnica.

O build final terminou com zero avisos e erros. Os 91 unitários finais passaram. O resumo usa `none` para TTL ausente, `unknown` para valores inválidos e preserva a representação técnica dos números JSON e dos tipos Extended JSON aceitos. Valores Decimal128 fora da faixa de `System.Decimal` também são resumidos como `unknown`. Os artefatos locais são `oc-07-007-final-build.log` e `oc-07-007-final-unit.trx`.

Sol revisou o diff. A mudança de alvo invalida a confirmação mesmo em A→B→A. Os campos do formulário passam pela comparação de igualdade final com os valores confirmados. O editor preserva o vínculo da aba e a origem do resultado multiconexão. O risco de escrever no destino errado ou incluir dados inesperados na auditoria é alto e foi exercitado com dublês. A confirmação nativa e a conexão MongoDB real permanecem como verificações manuais.
