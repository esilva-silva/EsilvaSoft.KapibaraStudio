using System.Buffers;
using System.Text;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.ClaudeCode;


internal readonly record struct LineRead(LineReadKind Kind, string? Text);
