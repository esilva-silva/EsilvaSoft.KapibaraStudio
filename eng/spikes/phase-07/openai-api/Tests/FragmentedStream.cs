using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace EsilvaSoft.KapibaraStudio.Spikes.OpenAiApi.Tests
{
internal sealed class FragmentedStream(byte[] bytes) : MemoryStream(bytes, writable: false)
    {
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken token = default) =>
            base.ReadAsync(buffer[..Math.Min(buffer.Length, 3)], token);
        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken token) =>
            base.ReadAsync(buffer, offset, Math.Min(count, 3), token);
    }

}
