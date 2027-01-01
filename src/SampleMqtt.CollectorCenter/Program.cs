using SampleMqtt;
using SampleMqtt.CollectorCenter.ReceivedHandles;
using SampleMqtt.DependencyInjection;
using SampleMqtt.ServiceDefaults;
using MQTTnet.Client;
using MQTTnet.Extensions.ManagedClient;
using MQTTnet.Protocol;

var builder = WebApplication.CreateBuilder(args);

// Controllers, OpenAPI, OpenTelemetry and health checks (see SampleMqtt.ServiceDefaults)
builder.AddServiceDefaults(typeof(Program).Assembly);

// Learn more about configuring SampleMqtt
builder.Services
    .AddEasyMqttClient(
        managedMqttClientOptions: new ManagedMqttClientOptionsBuilder()
        .WithAutoReconnectDelay(TimeSpan.FromSeconds(60))
        .WithClientOptions(
            new MqttClientOptionsBuilder()
            .WithClientId(builder.Environment.ApplicationName)
            .WithTcpServer("localhost", 1883)
            .WithCleanStart(false)
            .WithProtocolVersion(MQTTnet.Formatter.MqttProtocolVersion.V500)
            .WithSessionExpiryInterval(uint.MaxValue)
            .Build())
        .Build())
    .AddEasyMqttTopicReceivedFilter<TemperatureReceivedHandle>(
        new MqttTopicReceivedFilter
        {
            Topic = "home/temperature/#",
            QualityOfServiceLevel = MqttQualityOfServiceLevel.AtLeastOnce
        })
    .AddEasyMqttTopicReceivedFilter<TemperatureReceivedHandle>(
        new MqttTopicReceivedFilter
        {
            Topic = "home/temperature/data",
            QualityOfServiceLevel = MqttQualityOfServiceLevel.AtMostOnce
        })
    .AddEasyMqttTopicReceivedFilter<HumidityReceivedHandle>(
        new MqttTopicReceivedFilter
        {
            Topic = "home/humidity/#",
            QualityOfServiceLevel = MqttQualityOfServiceLevel.AtMostOnce
        });

var app = builder.Build();

app.UseServiceDefaults();

// Register the EasyMqtt middleware to handle MQTT messages
app.UseEasyMqtt();

await app.RunAsync().ConfigureAwait(false);