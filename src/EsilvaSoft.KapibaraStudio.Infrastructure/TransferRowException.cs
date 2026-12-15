using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using EsilvaSoft.KapibaraStudio.Core;
using MongoDB.Bson;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;

/// <summary>Line and field diagnostic without the source value, which may contain sensitive data.</summary>
public sealed class TransferRowException(int line, string field, string code, string message) : FormatException(message)
{
    public int Line { get; } = line;
    public string Field { get; } = field;
    public string Code { get; } = code;
}
