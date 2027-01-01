# sample-mqtt

[![Ask DeepWiki](https://img.shields.io/badge/Ask-DeepWiki-blue)](https://deepwiki.com/gordon-hung/sample-mqtt) [![codecov](https://codecov.io/github/gordon-hung/sample-mqtt/graph/badge.svg)](https://codecov.io/github/gordon-hung/sample-mqtt) [![Quality gate status](https://sonarcloud.io/api/project_badges/measure?project=gordon-hung_sample-mqtt&metric=alert_status)](https://sonarcloud.io/summary/new_code?id=gordon-hung_sample-mqtt) [![OSV-Scanner](https://github.com/gordon-hung/sample-mqtt/actions/workflows/osv-scanner.yml/badge.svg)](https://github.com/gordon-hung/sample-mqtt/actions/workflows/osv-scanner.yml)

[English](README.md) | **繁體中文**

以 [MQTTnet](https://github.com/dotnet/MQTTnet)（managed client）實作的 **MQTT** 發佈／訂閱範例。一個可重用的小型函式庫封裝用戶端，**Sensor** Web API 發佈溫度與濕度資料，**CollectorCenter** 訂閱並處理。兩個應用程式都會輸出 OpenTelemetry 追蹤與指標。

## 專案

| 專案 | 角色 |
|---|---|
| `SampleMqtt` | 函式庫：`IMqttClient`、`AddEasyMqttClient(...)`，發佈用的 topic **enqueue filter** 與訂閱用的 topic **received filter／handler**，以及追蹤用的訊息處理器。 |
| `SampleMqtt.Sensor` | 發佈端 Web API。`POST /api/Temperature` 發佈到 `home/temperature/data`；`POST /api/Humidity` 發佈到 `home/humidity/data`。 |
| `SampleMqtt.CollectorCenter` | 訂閱端。由 `TemperatureReceivedHandle` 與 `HumidityReceivedHandle` 處理收到的訊息。 |
| `SampleMqtt.ServiceDefaults` | 函式庫：兩個應用程式相同的 Web API 基礎設定（controller、OpenAPI、OpenTelemetry、健康檢查）。MQTT 用戶端與 topic 保留在各自的 `Program.cs`。 |

```
Sensor  --發佈-->  MQTT broker (localhost:1883)  --訂閱-->  CollectorCenter
         home/temperature/data
         home/humidity/data
```

## 技術堆疊

- .NET 11 / ASP.NET Core
- MQTTnet（`MQTTnet.Extensions.ManagedClient`）、Scrutor
- OpenTelemetry（OTLP、Prometheus）、Swagger UI／ReDoc／Scalar

## 快速開始

需求：[.NET 11 SDK](https://dotnet.microsoft.com/download) 與位於 `localhost:1883` 的 MQTT broker，例如 Eclipse Mosquitto：

```bash
docker run -d --name mosquitto -p 1883:1883 eclipse-mosquitto
# 或使用 ghlearning-easydocker 中的 mosquitto 服務
```

在不同終端機執行兩個應用程式，再對 Sensor API 送出資料：

```bash
dotnet build
dotnet run --project src/SampleMqtt.CollectorCenter
dotnet run --project src/SampleMqtt.Sensor
```

OTLP 端點由 `appsettings.json` 的 `OtelExporterOtlpEndpoint` 設定。

## 執行測試

```bash
dotnet test
```

`tests/SampleMqtt.Tests` 的測試會在測試程序內啟動自己的 MQTT broker，不需要外部 broker。

## 給 AI agent

儲存庫慣例與指令請見 [AGENTS.md](AGENTS.md)。
