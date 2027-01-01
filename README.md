# sample-mqtt

[![Ask DeepWiki](https://img.shields.io/badge/Ask-DeepWiki-blue)](https://deepwiki.com/gordon-hung/sample-mqtt) [![codecov](https://codecov.io/github/gordon-hung/sample-mqtt/graph/badge.svg)](https://codecov.io/github/gordon-hung/sample-mqtt) [![Quality gate status](https://sonarcloud.io/api/project_badges/measure?project=gordon-hung_sample-mqtt&metric=alert_status)](https://sonarcloud.io/summary/new_code?id=gordon-hung_sample-mqtt) [![OSV-Scanner](https://github.com/gordon-hung/sample-mqtt/actions/workflows/osv-scanner.yml/badge.svg)](https://github.com/gordon-hung/sample-mqtt/actions/workflows/osv-scanner.yml)

**English** | [繁體中文](README.zh-TW.md)

An **MQTT** publish/subscribe sample built on [MQTTnet](https://github.com/dotnet/MQTTnet) (managed client). A small reusable library wraps the client, a **Sensor** Web API publishes temperature and humidity readings, and a **CollectorCenter** subscribes and processes them. Both apps export OpenTelemetry traces and metrics.

## Projects

| Project | Role |
|---|---|
| `SampleMqtt` | Library: `IMqttClient`, `AddEasyMqttClient(...)`, topic **enqueue filters** for publishing and topic **received filters/handlers** for subscribing, plus a tracing message handler. |
| `SampleMqtt.Sensor` | Publisher Web API. `POST /api/Temperature` publishes to `home/temperature/data`; `POST /api/Humidity` publishes to `home/humidity/data`. |
| `SampleMqtt.CollectorCenter` | Subscriber. `TemperatureReceivedHandle` and `HumidityReceivedHandle` process the received messages. |
| `SampleMqtt.ServiceDefaults` | Library: the Web API plumbing that is the same in both apps (controllers, OpenAPI, OpenTelemetry, health checks). Each app keeps its MQTT client and topics in its own `Program.cs`. |

```
Sensor  --publish-->  MQTT broker (localhost:1883)  --subscribe-->  CollectorCenter
         home/temperature/data
         home/humidity/data
```

## Tech stack

- .NET 11 / ASP.NET Core
- MQTTnet (`MQTTnet.Extensions.ManagedClient`), Scrutor
- OpenTelemetry (OTLP, Prometheus), Swagger UI / ReDoc / Scalar

## Getting started

Prerequisites: [.NET 11 SDK](https://dotnet.microsoft.com/download) and an MQTT broker on `localhost:1883`, for example Eclipse Mosquitto:

```bash
docker run -d --name mosquitto -p 1883:1883 eclipse-mosquitto
# or use the mosquitto service from ghlearning-easydocker
```

Run both apps in separate terminals and post readings to the Sensor API:

```bash
dotnet build
dotnet run --project src/SampleMqtt.CollectorCenter
dotnet run --project src/SampleMqtt.Sensor
```

The OTLP endpoint is configured with `OtelExporterOtlpEndpoint` in `appsettings.json`.

## Running the tests

```bash
dotnet test
```

The tests in `tests/SampleMqtt.Tests` host their own MQTT broker inside the test process, so no external broker is needed.

## For AI agents

See [AGENTS.md](AGENTS.md) for repository conventions and commands.
