using System.Text;

namespace SampleMqtt.Tests;

internal sealed class RecordingHandle : IMqttTopicReceivedHandle
{
    private readonly TaskCompletionSource<string> _first = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public List<string> Payloads { get; } = [];

    public Task<string> First => _first.Task;

    public Task ReceivedHandledAsync(IReadOnlyCollection<byte> bytes, CancellationToken cancellationToken = default)
    {
        var payload = Encoding.UTF8.GetString([.. bytes]);
        Payloads.Add(payload);
        _first.TrySetResult(payload);
        return Task.CompletedTask;
    }
}
