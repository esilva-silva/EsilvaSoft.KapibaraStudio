using System.Security.Cryptography;
using System.Text;

namespace EsilvaSoft.KapibaraStudio.Core;

public sealed record ImportRestartDecision(bool CanRestartFromBeginning, string ReasonCode);
