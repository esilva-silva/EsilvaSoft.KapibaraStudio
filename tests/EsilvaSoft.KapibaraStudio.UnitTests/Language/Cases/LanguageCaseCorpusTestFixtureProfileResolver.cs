using System.Text.Json;
using System.Text.Json.Nodes;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Context;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests.Language.Cases;

internal sealed class LanguageCaseCorpusTestFixtureProfileResolver(ConnectionProfile profile) : ICompletionProfileResolver
{
    public ConnectionProfile? Resolve(Guid profileId) => profileId == profile.Id ? profile : null;
}
