using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests.Mcp;

internal sealed record McpBrokerFixtureChannel(Guid ChannelId, Guid PrincipalId, SecretReference ProofReference);
