# Changelog

All notable changes to Motor.NET are documented in this file.
The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [Unreleased]

### Breaking changes

- **Target frameworks:** All libraries now target `net10.0` and `net11.0`. Support for `net8.0` and `net9.0` was dropped.
- **Jaeger exporter removed:** The deprecated `OpenTelemetry.Exporter.Jaeger` package was removed (unfixed advisory
  [GHSA-38h3-2333-qx47](https://github.com/advisories/GHSA-38h3-2333-qx47)). Traces are always exported via OTLP.
  - The configuration section `JaegerExporter` is no longer read. Use the section `OtlpExporter` instead.
  - Without configuration, traces are now sent via gRPC to `http://localhost:4317` (previously UDP `localhost:6831`).
  - Removed `TelemetryHostBuilderExtensions.JaegerExporter`, `TracingHostBuilderExtensions.JaegerExporter` and
    `LogEvents.JaegerConfigurationFailed` (`Motor.Extensions.Diagnostics.Telemetry`).
  - See [Tracing (OpenTelemetry / OTLP)](./Readme.md#tracing-opentelemetry--otlp) for a migration guide.
- **`BackgroundService` behavior on .NET 10+:** `ExecuteAsync` of a plain `BackgroundService` now runs completely on a
  background thread ([.NET breaking change](https://learn.microsoft.com/en-us/dotnet/core/compatibility/extensions/10.0/backgroundservice-executeasync-task)).
  A service that uses another service that is not started yet no longer fails the host start deterministically.
  Use `StartedBackgroundService` to wait until the application has started.

### Changed

- Updated `Microsoft.Extensions.*`, `System.Text.Json`, `Microsoft.AspNetCore.Mvc.Testing` and
  `Microsoft.AspNetCore.OpenApi` to 10.0.16 (`net10.0`) / 11.0.1 (`net11.0`).
- Updated `Serilog.Extensions.Hosting` and `Serilog.Settings.Configuration` to 11.0.1, `Microsoft.SourceLink.GitHub`
  to 11.0.101 and `Testcontainers` (incl. Kafka, PostgreSql, RabbitMq) to 4.17.0.
- The Bridge Docker image is now based on `mcr.microsoft.com/dotnet/aspnet:11.0-alpine`.
- The build uses .NET SDK 11.0.100 (`global.json`); the Cake build project targets `net11.0` and CI builds `net10.0` and
  `net11.0`.

### Security

- Fixed vulnerable dependencies:
  - `System.Text.Json` 6.0.6 (GHSA-8g4q-xg66-9fp4)
  - `Microsoft.Build.Tasks.Git` 8.0.0 (GHSA-23fw-v26w-5fgq)
  - `SSH.NET` 2025.1.0, transitive via Testcontainers (GHSA-q939-rpr3-3284)
  - `System.Security.Cryptography.Pkcs` 10.0.8, transitive via Cake.Frosting in the build project (GHSA-846f-f764-76mx)

### Fixed

- `KafkaMessageConsumer`: Stopping or disposing the consumer no longer closes the native librdkafka handle while the
  poll loop is still running. This caused an access violation (`0xC0000005`) that crashed the process. The consumer now
  cancels the loop and waits (up to 30 seconds) for it to end before closing and disposing the consumer.
