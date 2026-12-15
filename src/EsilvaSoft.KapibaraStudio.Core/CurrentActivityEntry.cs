using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.Core;

public sealed record CurrentActivityEntry(
    string Kind,
    long? OperationId,
    string? Host,
    string? Operation,
    string? Namespace,
    bool? Active,
    long? SecondsRunning,
    bool? WaitingForLock,
    string? Locks,
    string? SessionTag,
    string? CommentTag);
