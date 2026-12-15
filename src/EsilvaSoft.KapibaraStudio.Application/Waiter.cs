namespace EsilvaSoft.KapibaraStudio.Application;

internal sealed class Waiter(int priority, long sequence)
{
    public int Priority { get; } = priority;
    public long Sequence { get; } = sequence;
    public TaskCompletionSource Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
}
