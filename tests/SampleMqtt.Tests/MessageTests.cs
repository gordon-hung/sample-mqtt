using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using MQTTnet;
using MQTTnet.Client;
using MQTTnet.Packets;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace SampleMqtt.Tests;

public sealed class MessageTests
{
    private readonly MQTTTopicReceivedManage _topics = new();
    private readonly RecordingHandle _handle = new();

    private static MqttApplicationMessageReceivedEventArgs Received(string? topic, string payload)
        => new(
            "client",
            new MqttApplicationMessage { Topic = topic, PayloadSegment = Encoding.UTF8.GetBytes(payload) },
            new MqttPublishPacket(),
            (_, _) => Task.CompletedTask);

    [Theory]
    [InlineData("home/data", "{\"Payload\":\"25.5\"}", "25.5")]
    [InlineData("home/data", "{\"Other\":1}", "{\"Other\":1}")]
    [InlineData("home/data", "not json", "not json")]
    [InlineData("home/other", "wildcard", "wildcard")]
    public async Task Received_Message_Reaches_The_Handle_Of_Its_Topic(string topic, string payload, string expected)
    {
        _topics.TryAdd(new MqttTopicReceivedFilter { Topic = topic == "home/data" ? topic : "home/#" }, _handle);
        var sut = new MqttApplicationMessageReceivedHandler(NullLogger<MqttApplicationMessageReceivedHandler>.Instance, _topics);

        await sut.HandleMessageAsync(Received(topic, payload));

        Assert.Equal(expected, Assert.Single(_handle.Payloads));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("unknown/topic")]
    public async Task Received_Message_Without_A_Handle_Is_Skipped(string? topic)
    {
        _topics.TryAdd(new MqttTopicReceivedFilter { Topic = "home/#" }, _handle);
        var sut = new MqttApplicationMessageReceivedHandler(NullLogger<MqttApplicationMessageReceivedHandler>.Instance, _topics);

        await sut.HandleMessageAsync(Received(topic, "{}"));

        Assert.Empty(_handle.Payloads);
    }

    [Fact]
    public async Task Trace_Handler_Continues_The_Trace_Of_The_Sender()
    {
        using var source = new ActivitySource(nameof(Trace_Handler_Continues_The_Trace_Of_The_Sender));
        using var listener = Listen(source);
        Activity? current = null;
        var inner = Substitute.For<IMqttApplicationMessageReceivedHandler>();
        inner.HandleMessageAsync(default!).ReturnsForAnyArgs(_ =>
        {
            current = Activity.Current;
            return Task.CompletedTask;
        });
        var sut = new MqttApplicationMessageTraceReceivedHandler(inner, source);
        var traceId = ActivityTraceId.CreateRandom().ToString();
        var spanId = ActivitySpanId.CreateRandom().ToString();

        await sut.HandleMessageAsync(Received("home/data", $$"""{"TraceId":"{{traceId}}","SpanId":"{{spanId}}"}"""));

        Assert.Equal(traceId, current?.TraceId.ToString());
        Assert.Equal(spanId, current?.ParentSpanId.ToString());
        Assert.Equal("home/data", current?.GetTagItem("mqtt.application.message.received.topic"));

        await sut.HandleMessageAsync(Received("home/data", "{}"));

        Assert.NotEqual(traceId, current?.TraceId.ToString());
    }

    [Fact]
    public async Task Message_Is_Enqueued_With_The_Current_Trace()
    {
        using var source = new ActivitySource(nameof(Message_Is_Enqueued_With_The_Current_Trace));
        using var listener = Listen(source);
        var client = Substitute.For<IMqttClient>();
        var envelope = string.Empty;
        client.EnqueueAsync("home/data", Arg.Do<string>(x => envelope = x)).Returns(Task.CompletedTask);

        await new MqttMessage(NullLogger<MqttMessage>.Instance, client, source).EnqueueAsync("home/data", "25.5");

        var json = JsonDocument.Parse(envelope).RootElement;
        Assert.Equal("25.5", json.GetProperty("Payload").GetString());
        Assert.Equal(32, json.GetProperty("TraceId").GetString()!.Length);
        Assert.Equal(16, json.GetProperty("SpanId").GetString()!.Length);
    }

    [Fact]
    public async Task Message_Reports_A_Failed_Enqueue()
    {
        using var source = new ActivitySource(nameof(Message_Reports_A_Failed_Enqueue));
        var client = Substitute.For<IMqttClient>();
        client.EnqueueAsync(default!, default!).ThrowsAsyncForAnyArgs(new InvalidOperationException("offline"));

        var error = await Assert.ThrowsAsync<InvalidOperationException>(
            () => new MqttMessage(NullLogger<MqttMessage>.Instance, client, source).EnqueueAsync("home/data", "25.5"));

        Assert.Equal("offline", error.Message);
    }

    private static ActivityListener Listen(ActivitySource source)
    {
        var listener = new ActivityListener
        {
            ShouldListenTo = x => x == source,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded
        };
        ActivitySource.AddActivityListener(listener);
        return listener;
    }
}
