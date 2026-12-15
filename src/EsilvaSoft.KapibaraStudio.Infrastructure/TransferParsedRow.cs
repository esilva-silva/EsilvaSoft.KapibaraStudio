using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using EsilvaSoft.KapibaraStudio.Core;
using MongoDB.Bson;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;


public sealed record TransferParsedRow(int Line, BsonDocument Document);
