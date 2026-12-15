# OC-08-004 — Separar edição de conexões

[Fase 08](../../09-Fases/fase-08.md) · [Índice](../README.md) · [kapibara-review-mvvm](../../skills/kapibara-review-mvvm/SKILL.md)

**Estado** Concluída · **Prioridade** P2 · **Risco** Médio

**Responsável** Sol · **Revisão** Terra

[Dupla específica desta ficha](../README.md#subagentes) · Conferir a experiência no Desktop e apontar lacunas de evidência visual ou de interação.

**Dependências** — [OC-08-001](../../tasks/fase-08/OC-08-001-revisar-composicao-da-janela.md).

## Objetivo e ponto de partida

Isolar rascunho de edição e aplicar perfil apenas após confirmação.

Na revisão inicial, [ConnectionsViewModel](../../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/ConnectionsViewModel.cs) está em `Desktop` (59 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — IntegrationTests. A prova de referência é [ProfileEditorIntegrationTests](../../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/ProfileEditorIntegrationTests.cs) em `IntegrationTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../05-Testes/testes-de-interface.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de ConnectionsViewModel antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Editar um perfil em memória e comparar a seleção e as operações da janela após Esc.
3. Implementar somente a mudança delimitada pelo objetivo e conferir o impacto nos consumidores. Ler design system e regras do Desktop. Inspecionar PNGs sempre que houver alteração visual.
4. Teste Esc no modal, F6 no editor e retorno de foco. Examine PNGs reais e diferencie ensaio nativo. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] Cancelar o modal deixa perfil e consulta da janela proprietária intactos.
- [x] Matriz de ações, destinatários, foco e regressões visuais.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. Integração manual fora do CI. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.IntegrationTests/EsilvaSoft.KapibaraStudio.IntegrationTests.csproj --no-build --no-restore --filter "FullyQualifiedName~ProfileEditorIntegrationTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter apenas a unidade alterada e seus chamadores. Repetir a caracterização mantendo fixtures válidas, formatos e proteções existentes.

**Evidências e pendências** — Dois testes passaram. O modal fecha com Esc, preserva o perfil e deixa a consulta da janela proprietária concluir. A execução usou armazenamento sintético. [Registro da execução](../../evidencias/oc-08-004-edicao-no-modal.md)
