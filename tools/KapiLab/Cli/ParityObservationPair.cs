using System.Text.Json;
using System.Security.Cryptography;
using System.Text;
using EsilvaSoft.KapibaraStudio.KapiLab.Core;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Cli;

internal sealed record ParityObservationPair(string Schema, string Level, ParityObservation Expected, ParityObservation Actual);
