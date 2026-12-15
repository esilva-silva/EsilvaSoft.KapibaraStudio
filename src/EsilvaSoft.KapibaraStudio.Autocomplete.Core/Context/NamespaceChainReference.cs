namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core.Context;

internal sealed record NamespaceChainReference(NamespaceTarget Target, NamespaceChainReceiver Receiver, bool IsStatic = true);
