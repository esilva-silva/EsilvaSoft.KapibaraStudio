using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.CodexAppServer;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Codex;

public enum CodexSubscriptionState { SignedOut, Authenticated, OtherAuthentication, InvalidResponse }
