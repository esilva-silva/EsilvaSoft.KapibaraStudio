# OC-05-006 — Separar doubles de testes

[Fase 05](../../09-Fases/fase-05.md) · [Índice](../README.md) · [kapibara-split-types](../../skills/kapibara-split-types/SKILL.md)

**Estado** Pendente · **Prioridade** P2 · **Risco** Médio

**Responsável** Sol · **Revisão** Luna

[Dupla da skill](../README.md#subagentes) · Conferir nomes, contagens e referências contra os arquivos e resultados do lote.

**Dependências** — [OC-05-005](../../tasks/fase-05/OC-05-005-separar-tipos-de-apresentacao.md).

## Objetivo e ponto de partida

Extrair doubles aninhados para arquivos internos da fixture e isolar estado por teste.

Na revisão inicial, [AppUpdateStorageContractTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AppUpdateStorageContractTests.cs) está em `UnitTests` (244 linhas no arquivo, 6 declarações de tipo). Verificar consumidores internos e indiretos por DI ou binding. A prova de referência é [AppUpdateStorageContractTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AppUpdateStorageContractTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../03-Padroes/organizacao-arquivos.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de AppUpdateStorageContractTests antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Eliminar captura de membros privados da fixture pelos doubles e construir as dependências por caso.
3. Implementar somente a mudança delimitada pelo objetivo e conferir o impacto nos consumidores. Manter só a declaração manual exigida por gerador. Evitar ampliar visibilidade.
4. Preserve uma declaração manual exigida por gerador e confira XAML, reflexão e descoberta NUnit. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [ ] Repetição em ordem diferente conserva contagens, descarte e resultado.
- [ ] Mapa tipo-arquivo e prova sintática sem aumento de API pública.
- [ ] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "FullyQualifiedName~AppUpdateStorageContractTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter apenas a unidade alterada e seus chamadores. Repetir a caracterização mantendo fixtures válidas, formatos e proteções existentes.

**Evidências e pendências** — Sem execução registrada. Preencher o [modelo](../../templates/evidencia.md) com revisão, ambiente, resultado, lacuna e próximo passo. Aplicar o [checklist comum](../../CHECKLIST.md).
