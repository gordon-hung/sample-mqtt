using MQTTnet.Client;

namespace SampleMqtt;

public interface IMqttApplicationMessageReceivedHandler
{
    Task HandleMessageAsync(MqttApplicationMessageReceivedEventArgs arg);
}