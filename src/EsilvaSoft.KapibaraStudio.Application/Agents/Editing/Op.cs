using System.Text;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents.Editing;

internal enum Op : byte
{
    Equal,
    Delete,
    Insert,
}
