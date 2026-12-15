# OC-07-006 — Reinício da importação avulsa

[Ficha](../tasks/fase-07/OC-07-006-isolar-retomada-de-importacao.md) · [Fase 07](../09-Fases/fase-07.md)

**Ambiente** Windows, SDK .NET 10.0.405, 14/12/2026. Revisão base `2f00200` com os lotes anteriores no workspace.

## Caracterização

Uma carga sintética de 501 documentos confirma o primeiro lote de 500. A segunda escrita e a limpeza falham. O recibo conserva o primeiro lote confirmado, os contadores, o identificador e os hashes e permanece em `NeedsReview`.

| Tentativa | Resultado verificado |
| --- | --- |
| Destino ainda ocupado | A retomada é recusada. |
| Política diferente da armazenada no recibo | A inspeção e a execução recusam a divergência antes do reset. |
| Mesmo caminho e tamanho, último `_id` alterado | A mudança nos bytes é detectada pelo hash e o recibo é preservado. |
| Limpeza humana do destino e retorno à fonte e política originais | Um único reset permite recomeçar do primeiro registro, com lotes de 500 e 1 e sem pular a escrita já confirmada na tentativa anterior. |

O recorte atua na vinculação de checkpoints do importador avulso. A prova não usa MongoDB real. O build Windows passou com zero avisos e erros e os 20 casos selecionados passaram antes da extração. [Importador avulso](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure/MongoStandaloneDocumentImportService.cs) · [Prova dos 501 documentos](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/MongoDatabaseExportImportTests.cs)

**Rastreabilidade local** oc-07-006-before-build.log e oc-07-006-before-unit.trx em `tmp/oc07-validation`.

## Extração e aceite

`StandaloneImportBinding` preserva a identidade e a geração do perfil, o alvo, o hash do caminho, o digest da fonte e a ordem dos campos do JSON usado no hash do plano. Ele compartilha a avaliação do recibo entre a inspeção e a execução. O serviço continua responsável pelo destino vazio, pelas duas leituras, pelos lotes e pela compensação. O reset usa o recibo anterior inteiro como pré-condição e mantém seu identificador e total.

O serviço de importação avulsa passou de 335 para 296 linhas físicas. O vínculo extraído tem 59 linhas. Sol revisou o reset, o hash, a ordem, o progresso e os tokens. A prova nova recusa divergência de plano ou fonte no mesmo caminho. Ela não simula dois chamadores concorrendo no mesmo reset.

O build Windows passou com zero avisos e erros. Os 20 unitários passaram após a extração. As 22 integrações conjuntas incluem quatro casos de recuperação de checkpoint, 15 guardas e três casos Headless do Workspace. [Vínculo](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure/StandaloneImportBinding.cs)

**Rastreabilidade local posterior** oc-07-006-after-unit.trx e oc-07-006-007-after-integration.trx em `tmp/oc07-validation`.
