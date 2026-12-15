# OC-09-004 — Paridade de chaves, formatos e leitura JSON

[Ficha](../tasks/fase-09/OC-09-004-verificar-paridade-de-formatos.md) · [Fase 09](../09-Fases/fase-09.md)

**Ambiente** Windows, SDK .NET 10.0.405, 14/12/2026. Revisão base `2f00200` com os lotes anteriores no workspace.

## Provas de conteúdo

A seleção de 57 casos passou antes do recorte do leitor. O novo teste compara as chaves de cada idioma diretamente ao inglês antes do fallback. A prova de formato usa `CompositeFormat.Parse` e conta as ocorrências de cada índice. Ela aceita outra ordem para os mesmos argumentos e assinala argumento ausente, excedente, repetido em quantidade diferente ou formato inválido com cultura e chave.

Sete chaves contêm exemplos literais com chaves. São `connectionUriNote`, `updateJsonExample`, `partialFilter`, `collationOptional`, `wildcardProjection`, `validatorJson` e `filterReset`. Os exemplos são preservados como texto. A prova separada de `identifierFilterLine` cobre chaves escapadas em torno de um argumento real.

## Provas do leitor e aceite

O mesmo parser recebe o stream incorporado ou um stream de teste em memória. O chamador conserva a propriedade do stream. Os casos sintéticos verificam propriedade repetida no mesmo JSON, documento truncado e chave atribuída a duas famílias. O erro de colisão identifica o recurso, a chave e as duas famílias. A primeira atribuição é preservada.

O build posterior passou com zero avisos ou erros. A seleção inicial depois do recorte aprovou 59 unitários e a execução após acrescentar a colisão entre famílias aprovou 60. Também passaram 20 integrações, incluindo as guardas de arquitetura, e uma integração explícita que confirmou as mesmas somas dos 8.676 valores e da ordem. Luna revisou o parser, os diagnósticos e o escopo dos exemplos literais. [Fixture](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/LocalizationViewModelTestsCatalogFormats.cs) · [Carregador](../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/DesktopLocalizationCatalog.cs)

Os quatro PNGs de Arquivos a 960×620 e 100% mostram as ações no idioma selecionado e o mesmo script com `$numberLong`. A inspeção visual dessa rodada usou o tema claro. O nome longo da pasta e o caminho ficam truncados na lateral, como na linha de base. [Paridade da migração](oc-09-002-recursos-incorporados.md)

**Rastreabilidade local** `oc-09-004-before.trx`, `oc-09-004-final.trx`, `oc-09-004-integration.trx`, `oc-09-004-snapshot.trx` e `oc-09-004-parity.log` em `tmp/oc09-validation`. PNGs nos diretórios `render-e10ea668db6742bcaba51666ff05499d`, `render-ce9ecce59feb45729a799283d89bc201`, `render-a44b7e2ae6224d6ca9d56dc32f25846b` e `render-8f865983c6e34b94a887f7b2cf5e4f36`.
