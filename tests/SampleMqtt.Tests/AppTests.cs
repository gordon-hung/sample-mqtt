using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NSubstitute;
using OpenTelemetry.Instrumentation.AspNetCore;
using SampleMqtt.CollectorCenter.ReceivedHandles;
using SampleMqtt.Sensor.Controllers;

namespace SampleMqtt.Tests;

public sealed class AppTests
{
    [Theory]
    [InlineData("/api/Temperature", "home/temperature/data", "Temperature")]
    [InlineData("/api/Humidity", "home/humidity/data", "msg")]
    public async Task Sensor_Publishes_The_Posted_Reading(string path, string topic, string property)
    {
        using var factory = new IsolatedAppFactory<TemperatureController>();
        using var client = factory.CreateClient();
        var payload = string.Empty;
        await factory.MqttClient.EnqueueAsync(topic, Arg.Do<string>(x => payload = x));

        using var response = await client.PostAsJsonAsync(path, 25.5);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var reading = JsonElement.Parse(JsonElement.Parse(payload).GetProperty("Payload").GetString()!);
        Assert.Equal(25.5, reading.GetProperty(property).GetDouble());
    }

    [Fact]
    public async Task Sensor_Registers_Its_Topics_And_Starts_The_Client()
    {
        using var factory = new IsolatedAppFactory<TemperatureController>();
        using var client = factory.CreateClient();

        var topics = factory.Services.GetRequiredService<IMqttTopicEnqueueManage>();

        Assert.True(topics.TryGetValue("home/temperature/data", out _));
        Assert.True(topics.TryGetValue("home/humidity/data", out _));
        await factory.MqttClient.Received(1).StartAsync();
    }

    [Fact]
    public async Task CollectorCenter_Registers_Its_Handles_And_Starts_The_Client()
    {
        using var factory = new IsolatedAppFactory<TemperatureReceivedHandle>();
        using var client = factory.CreateClient();

        var topics = factory.Services.GetRequiredService<IMqttTopicReceivedManage>();

        Assert.True(topics.TryGetValue("home/temperature/#", out IMqttTopicReceivedHandle all));
        Assert.IsType<TemperatureReceivedHandle>(all);
        Assert.True(topics.TryGetValue("home/temperature/data", out IMqttTopicReceivedHandle data));
        Assert.IsType<TemperatureReceivedHandle>(data);
        Assert.True(topics.TryGetValue("home/humidity/#", out IMqttTopicReceivedHandle humidity));
        Assert.IsType<HumidityReceivedHandle>(humidity);
        await factory.MqttClient.Received(1).StartAsync();
    }

    [Theory]
    [InlineData("Development", "/live", HttpStatusCode.OK)]
    [InlineData("Development", "/healthz", HttpStatusCode.OK)]
    [InlineData("Development", "/openapi/v1.json", HttpStatusCode.OK)]
    [InlineData("Production", "/openapi/v1.json", HttpStatusCode.NotFound)]
    public async Task Endpoint_Responds(string environment, string path, HttpStatusCode expected)
    {
        using var sensor = new IsolatedAppFactory<TemperatureController>(environment);
        using var collector = new IsolatedAppFactory<TemperatureReceivedHandle>(environment);
        using var sensorClient = sensor.CreateClient();
        using var collectorClient = collector.CreateClient();

        using var sensorResponse = await sensorClient.GetAsync(path);
        using var collectorResponse = await collectorClient.GetAsync(path);

        Assert.Equal(expected, sensorResponse.StatusCode);
        Assert.Equal(expected, collectorResponse.StatusCode);
    }

    [Theory]
    [InlineData("/api/temperature", true)]
    [InlineData("/live", false)]
    [InlineData("/metrics", false)]
    [InlineData("/app.js", false)]
    [InlineData("/openapi/v1.json", false)]
    [InlineData("/scalar/v1", false)]
    public void Only_Business_Requests_Are_Traced(string path, bool expected)
    {
        using var factory = new IsolatedAppFactory<TemperatureController>();
        var options = factory.Services.GetRequiredService<IOptionsMonitor<AspNetCoreTraceInstrumentationOptions>>().CurrentValue;
        var context = new DefaultHttpContext();
        context.Request.Path = path;

        Assert.Equal(expected, options.Filter!(context));
    }

    [Fact]
    public async Task Received_Handles_Print_The_Payload()
    {
        var original = Console.Out;
        using var output = new StringWriter();
        Console.SetOut(output);
        try
        {
            await new TemperatureReceivedHandle().ReceivedHandledAsync(Encoding.UTF8.GetBytes("25.5"));
            await new HumidityReceivedHandle().ReceivedHandledAsync(Encoding.UTF8.GetBytes("60"));
        }
        finally
        {
            Console.SetOut(original);
        }

        Assert.Contains("Payload:25.5", output.ToString());
        Assert.Contains("Payload:60", output.ToString());
    }
}
