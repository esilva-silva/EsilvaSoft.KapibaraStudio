using System;
using System.Text;

namespace EsilvaSoft.KapibaraStudio.Spikes.OpenAiApi
{
internal sealed class ToolCallBuilder
    {
        public string? CallId { get; set; }
        public string? Name { get; set; }
        public StringBuilder Arguments { get; } = new();
    }

}
