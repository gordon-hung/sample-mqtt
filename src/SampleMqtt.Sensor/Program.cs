using SampleMqtt;
using SampleMqtt.DependencyInjection;
using SampleMqtt.ServiceDefaults;
using MQTTnet.Client;
using MQTTnet.Extensions.ManagedClient;
using MQTTnet.Protocol;

var builder = WebApplication.CreateBuilder(args);

// Controllers, OpenAPI, OpenTelemetry and health checks (see SampleMqtt.ServiceDefaults)
builder.AddServiceDefaults(typeof(Program).Assembly);

// Learn more about configuring SampleMqtt
builder.Services.AddEasyMqttClient(
    managedMqttClientOptions: new ManagedMqttClientOptionsBuilder()
    .WithAutoReconnectDelay(TimeSpan.FromSeconds(60))
    .WithClientOptions(
        new MqttClientOptionsBuilder()
        .WithClientId(builder.Environment.ApplicationName)
        .WithTcpServer("localhost", 1883)
        .Build())
    .Build())
    .AddEasyMqttTopicEnqueueFilter(
    new MqttTopicEnqueueFilter
    {
        Topic = $"home/temperature/data",
        QualityOfServiceLevel = MqttQualityOfServiceLevel.AtLeastOnce,
        Retain = false
    })
    .AddEasyMqttTopicEnqueueFilter(
    new MqttTopicEnqueueFilter
    {
        Topic = $"home/humidity/data",
        QualityOfServiceLevel = MqttQualityOfServiceLevel.AtMostOnce,
        Retain = false
    });

var app = builder.Build();

app.UseServiceDefaults();

// Enable SampleMqtt middleware to handle MQTT messages
app.UseEasyMqtt();

await app.RunAsync().ConfigureAwait(false);