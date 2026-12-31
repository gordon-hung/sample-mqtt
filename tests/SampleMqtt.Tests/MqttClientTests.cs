using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.DependencyInjection;
using MQTTnet;
using MQTTnet.Client;
using MQTTnet.Extensions.ManagedClient;
using MQTTnet.Server;
using SampleMqtt.DependencyInjection;

namespace SampleMqtt.Tests;

/// <summary>
/// Runs the real client against a broker that lives inside the test process and only listens on the loopback address.
/// </summary>
public sealed class MqttClientTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    [Fact]
    public async Task Enqueued_Message_Comes_Back_Through_The_Broker()
    {
        var port = GetFreePort();
        using var broker = new MqttFactory().CreateMqttServer(new MqttServerOptionsBuilder()
            .WithDefaultEndpoint()
            .WithDefaultEndpointBoundIPAddress(IPAddress.Loopback)
            .WithDefaultEndpointBoundIPV6Address(IPAddress.None)
            .WithDefaultEndpointPort(port)
            .Build());
        var subscribed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        broker.ClientSubscribedTopicAsync += _ =>
        {
            subscribed.TrySetResult();
            return Task.CompletedTask;
        };
        await broker.StartAsync();

        await using var provider = CreateServices(port);
        var handle = new RecordingHandle();
        provider.GetRequiredService<IMqttTopicReceivedManage>().TryAdd(new MqttTopicReceivedFilter { Topic = "home/#" }, handle);
        var client = provider.GetRequiredService<IMqttClient>();
        await client.StartAsync();
        await subscribed.Task.WaitAsync(Timeout);

        await provider.GetRequiredService<IMqttMessage>().EnqueueAsync("home/data", "25.5");

        Assert.Equal("25.5", await handle.First.WaitAsync(Timeout));
        await client.StopAsync();
        await broker.StopAsync();
    }

    [Fact]
    public async Task Unregistered_Topic_Cannot_Be_Enqueued()
    {
        await using var provider = CreateServices(GetFreePort());

        var error = await Assert.ThrowsAsync<Exception>(
            () => provider.GetRequiredService<IMqttClient>().EnqueueAsync("unknown/topic", "25.5"));

        Assert.Contains("unknown/topic", error.Message);
    }

    private static ServiceProvider CreateServices(int port)
        => new ServiceCollection()
            .AddLogging()
            .AddSingleton(new ActivitySource(nameof(MqttClientTests)))
            .AddEasyMqttClient(new ManagedMqttClientOptionsBuilder()
                .WithClientOptions(new MqttClientOptionsBuilder().WithTcpServer("127.0.0.1", port).Build())
                .Build())
            .AddEasyMqttTopicEnqueueFilter(new MqttTopicEnqueueFilter { Topic = "home/data" })
            .BuildServiceProvider();

    private static int GetFreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
