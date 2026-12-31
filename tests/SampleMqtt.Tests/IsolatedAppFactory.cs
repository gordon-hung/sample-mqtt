using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NSubstitute;

namespace SampleMqtt.Tests;

/// <summary>
/// Hosts the startup pipeline of the app that contains <typeparamref name="TMarker"/> in memory. The MQTT client is a
/// substitute and the OpenTelemetry exporters are removed, so nothing leaves the process.
/// </summary>
internal sealed class IsolatedAppFactory<TMarker>(string environment = "Development") : WebApplicationFactory<TMarker>
    where TMarker : class
{
    public IMqttClient MqttClient { get; } = Substitute.For<IMqttClient>();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
        => builder
            .UseEnvironment(environment)
            .UseSetting("OtelExporterOtlpEndpoint", "http://otlp.invalid:4317/")
            .ConfigureTestServices(services =>
            {
                services.AddSingleton(MqttClient);

                foreach (var descriptor in services
                    .Where(x => x.ServiceType == typeof(IHostedService)
                        && (x.ImplementationType ?? x.ImplementationFactory?.Method.DeclaringType)?.Assembly.GetName().Name is { } name
                        && name.StartsWith("OpenTelemetry", StringComparison.Ordinal))
                    .ToArray())
                {
                    services.Remove(descriptor);
                }
            });
}
