using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Motor.Extensions.Hosting.CloudEvents;
using OpenTelemetry.Exporter;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Motor.Extensions.Diagnostics.Telemetry;

public static class TelemetryHostBuilderExtensions
{
    public static readonly string OtlpExporter = "OtlpExporter";
    public static readonly string OpenTelemetry = "OpenTelemetry";
    public static readonly string AttributeMotorNetEnvironment = "motor.net.environment";
    public static readonly string AttributeMotorNetLibraryVersion = "motor.net.libversion";

    extension(IHostApplicationBuilder hostBuilder)
    {
        public IHostApplicationBuilder ConfigureMotorTelemetry()
        {
            Activity.DefaultIdFormat = ActivityIdFormat.W3C;
            Activity.ForceDefaultIdFormat = true;

            hostBuilder.Services.Configure<OtlpExporterOptions>(hostBuilder.Configuration.GetSection(OtlpExporter));

            var telemetryOptions = new OpenTelemetryOptions();
            hostBuilder.Configuration.GetSection(OpenTelemetry).Bind(telemetryOptions);
            hostBuilder.Services.AddSingleton(telemetryOptions);
            hostBuilder
                .Services.AddOpenTelemetry()
                .WithTracing(builder =>
                {
                    builder
                        .AddAspNetCoreInstrumentation(options =>
                        {
                            options.Filter = TelemetryRequestFilter(telemetryOptions);
                        })
                        .AddSource(OpenTelemetryOptions.DefaultActivitySourceName)
                        .AddSource(telemetryOptions.Sources.ToArray())
                        .SetMotorSampler(telemetryOptions)
                        .AddOtlpExporter();
                    if (builder is IDeferredTracerProviderBuilder deferredTracerProviderBuilder)
                    {
                        deferredTracerProviderBuilder.Configure(
                            (provider, providerBuilder) =>
                            {
                                providerBuilder.ConfigureResource(resourceBuilder =>
                                {
                                    var applicationNameService = provider.GetRequiredService<IApplicationNameService>();
                                    resourceBuilder
                                        .AddAttributes(
                                            new Dictionary<string, object>
                                            {
                                                {
                                                    AttributeMotorNetEnvironment,
                                                    hostBuilder.Environment.EnvironmentName.ToLower()
                                                },
                                                {
                                                    AttributeMotorNetLibraryVersion,
                                                    applicationNameService.GetLibVersion()
                                                },
                                            }
                                        )
                                        .AddService(
                                            applicationNameService.GetFullName(),
                                            serviceVersion: applicationNameService.GetVersion()
                                        );
                                });
                            }
                        );
                    }
                });

            return hostBuilder;
        }
    }

    private static Func<HttpContext, bool> TelemetryRequestFilter(OpenTelemetryOptions openTelemetryOptions) =>
        req =>
            !openTelemetryOptions.FilterOutTelemetryRequests
            || !req.Request.Path.StartsWithSegments("/metrics") && !req.Request.Path.StartsWithSegments("/health");

    private static TracerProviderBuilder SetMotorSampler(
        this TracerProviderBuilder builder,
        OpenTelemetryOptions options
    )
    {
        Sampler sampler = options.SamplingProbability switch
        {
            >= 1 => new AlwaysOnSampler(),
            _ => new TraceIdRatioBasedSampler(options.SamplingProbability),
        };

        builder.SetSampler(new ParentBasedSampler(sampler));
        return builder;
    }
}
