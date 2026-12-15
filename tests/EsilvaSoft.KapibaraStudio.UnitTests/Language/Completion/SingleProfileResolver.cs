using EsilvaSoft.KapibaraStudio.Application.SchemaLearning;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests.Language.Completion;

internal sealed class SingleProfileResolver(ConnectionProfile profile) : ICompletionProfileResolver
{
    public ConnectionProfile? Resolve(Guid profileId) => profileId == profile.Id ? profile : null;
}
