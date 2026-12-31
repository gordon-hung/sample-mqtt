using MQTTnet.Protocol;

namespace SampleMqtt.Tests;

public sealed class TopicManageTests
{
    [Fact]
    public void Enqueue_Topics_Are_Unique_And_Case_Insensitive()
    {
        var sut = new MqttTopicEnqueueManage();
        var filter = new MqttTopicEnqueueFilter { Topic = "home/data", QualityOfServiceLevel = MqttQualityOfServiceLevel.AtLeastOnce, Retain = true };

        Assert.True(sut.TryAdd(filter));
        Assert.False(sut.TryAdd(new MqttTopicEnqueueFilter { Topic = "HOME/DATA" }));
        Assert.True(sut.TryGetValue("Home/Data", out var found));
        Assert.Same(filter, found);
        Assert.True(sut.TryRemove("home/data"));
        Assert.False(sut.TryGetValue("home/data", out _));
        Assert.Equal("TopicEnqueue: [Topic=home/data] [QualityOfServiceLevel=AtLeastOnce] [Retain=True]", filter.ToString());
    }

    [Fact]
    public async Task Received_Topics_Are_Unique_And_Case_Insensitive()
    {
        var sut = new MQTTTopicReceivedManage();
        var filter = new MqttTopicReceivedFilter { Topic = "home/#" };
        var handle = new RecordingHandle();
        Assert.True(sut.IsMqttTopicReceivedFilterEmpty);
        Assert.True(sut.IsMqttTopicReceivedHandleEmpty);

        Assert.True(sut.TryAdd(filter, handle));

        Assert.Throws<Exception>(() => sut.TryAdd(new MqttTopicReceivedFilter { Topic = "HOME/#" }, handle));
        Assert.True(sut.TryGetValue("Home/#", out MqttTopicReceivedFilter foundFilter));
        Assert.Same(filter, foundFilter);
        Assert.True(sut.TryGetValue("Home/#", out IMqttTopicReceivedHandle foundHandle));
        Assert.Same(handle, foundHandle);
        Assert.Same(filter, Assert.Single(await sut.GetMqttTopicReceivedFilters().ToListAsync()));
        Assert.StartsWith("TopicFilter: [Topic=home/#]", filter.ToString());

        Assert.True(sut.TryRemove("home/#"));
        Assert.False(sut.TryRemove("home/#"));
        Assert.True(sut.IsMqttTopicReceivedFilterEmpty);
        Assert.True(sut.IsMqttTopicReceivedHandleEmpty);
    }
}
