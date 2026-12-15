using System.Text.Json;
using System.Text;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using MongoDB.Bson;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;
internal sealed record PreviewView(string Name, string ViewOn, IReadOnlyList<string> Pipeline, string? Collation);
