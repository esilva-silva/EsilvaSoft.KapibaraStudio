# OC-07-001 — Isolamento do proprietário LiteDB

[Ficha](../tasks/fase-07/OC-07-001-isolar-banco-local.md) · [Fase 07](../09-Fases/fase-07.md)

**Ambiente** Windows, SDK .NET 10.0.405, 14/12/2026. Revisão base `2f00200` com os lotes anteriores no workspace.

## Caracterização

As interfaces de persistência registradas em DI resolvem a fachada única e os colaboradores internos usam o acesso ao arquivo dessa fachada. A prova delega à própria factory da composição, conta as criações e usa escopos que resolvem as interfaces de sessão, de perfil e de checkpoint. A sonda exclusiva confirma a retenção do arquivo enquanto o proprietário está ativo e sua liberação depois que o contêiner é descartado.

O cenário de migração abre um documento de sessão v1 em uma base sintética. O repositório lê v2 em memória, grava explicitamente pelo caminho normal e reabre o arquivo em sequência por dois novos contêineres. O conteúdo do documento persistido mantém rascunho, perfil e versão. A comparação abrange o documento de sessão, pois o arquivo também contém índices e metadados internos do LiteDB.

O cenário negativo semeia dois perfis sintéticos com o mesmo nome e fecha a conexão de preparação antes de resolver a DI. Ao criar o índice único, a resolução lança a exceção esperada. O baseline Windows evidencia que o arquivo auxiliar `workspace-log.db` continua bloqueado depois da falha. A limpeza da pasta sintética também falha por causa desse handle. Nenhum dado de usuário está envolvido.

Após corrigir a tipagem da fixture indicada pelo analisador, o build Windows passou com zero avisos e erros. Foram 29 aprovações e uma falha esperada no cenário de nomes duplicados.

O baseline Linux reproduziu o bloqueio nativo na própria sonda do arquivo principal. O build passou com zero avisos e erros e a seleção Linux teve sete aprovações e uma falha esperada. Antes disso, a compilação não terminou porque a área temporária em memória do WSL ficou cheia. A repetição retomou o mesmo snapshot descartável após liberar espaço de execuções encerradas.

## Correção e revisão

O construtor mantém o mesmo `LiteDatabase`, portão e ordem de inicialização. Uma falha antes de publicar a instância em DI chama o descarte do proprietário antes de relançar. Isso permite liberar tanto o arquivo principal quanto o arquivo auxiliar mesmo quando o contêiner nunca recebeu o objeto. Os índices e as rotas de migração permanecem inalterados.

Sol conferiu a ordem de inicialização e os aliases. Uma segunda falha ocorrida dentro do próprio `LiteDatabase.Dispose` pode encobrir a causa inicial e ficou fora da prova. A integração verificada cobre a falha de índice quando o descarte conclui.

No Windows, as 49 integrações passaram após a correção, incluindo a sonda exclusiva, a reabertura com os dois documentos sintéticos preservados, a migração da sessão e as guardas. No Ubuntu WSL, o restore bloqueado e build direcionado passaram sem avisos ou erros e os oito testes selecionados passaram. O snapshot posterior foi construído em uma pasta temporária no disco Linux, após o limite da área temporária em memória interromper a primeira tentativa.

[Proprietário](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure.System/LiteDbConnectionProfileRepository.cs) · [Provas de ciclo de vida](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/LiteDbConnectionProfileRepositoryLifetimeTests.cs)

**Rastreabilidade local** oc-07-001-before-integration.trx, oc-07-001-after-build.log e oc-07-001-after-integration.trx em `tmp/oc07-validation`. oc-07-001-baseline-resumed.log e oc-07-001-after-disk.log em `tmp/oc-linux-sdk-10.0.405`.
