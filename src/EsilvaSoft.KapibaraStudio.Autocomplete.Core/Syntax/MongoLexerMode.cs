using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;

namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core.Syntax;


/// <summary>Script: '/' may start a regex literal. Json: '/' is never a regex.</summary>
public enum MongoLexerMode : byte { Script, Json }
