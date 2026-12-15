using System.Text;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents.Editing;

internal readonly record struct Region(int AStart, int AEnd, int BStart, int BEnd);
