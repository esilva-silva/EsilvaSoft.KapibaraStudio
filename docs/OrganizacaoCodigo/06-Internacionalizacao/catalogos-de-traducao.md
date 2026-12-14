# Recursos JSON por idioma e contexto

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-09-001](../tasks/fase-09/OC-09-001-definir-catalogo-efetivo.md) · [OC-09-002](../tasks/fase-09/OC-09-002-incorporar-recursos-json.md) · [OC-09-004](../tasks/fase-09/OC-09-004-verificar-paridade-de-formatos.md)

Propor Localization/<idioma>/<contexto>.json no Desktop como EmbeddedResource. Usar pt-BR, en, es e zh-CN. Cada conjunto terá common.json para ações gerais, connections.json para perfis, workspace.json para abas, agents.json para chat, settings.json para preferências e errors.json para falhas. Total de 24 arquivos UTF-8.

Guardar objetos planos de chave para texto. Exemplo em common.json de pt-BR — `{"save":"Salvar","open":"Abrir"}`. Preservar a grafia e comparar ordinalmente. Detectar nome duplicado durante leitura antes de materializar o dicionário. Verificar colisão entre contextos e presença dos recursos no pacote publicado, inclusive no Linux.

Conferir o valor efetivo de tuplas, sobreposições e marca do produto. Validar a união das chaves sem fallback, usando o inglês como referência de formato. Rejeitar valor vazio indevido. Erro de recurso deve ser diagnosticável e não pode sair como tradução vazia silenciosa.

**Referências na revisão inicial** — [LocalizationViewModel](../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/LocalizationViewModel.cs) · [LocalizationViewModelTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/LocalizationViewModelTests.cs).
