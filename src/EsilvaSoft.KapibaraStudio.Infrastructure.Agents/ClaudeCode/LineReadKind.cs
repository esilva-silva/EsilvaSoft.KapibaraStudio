using System.Buffers;
using System.Text;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.ClaudeCode;


internal enum LineReadKind
{
    Line,
    Oversized,
    InvalidEncoding,
    TotalLimitExceeded,
    EndOfStream,
}
