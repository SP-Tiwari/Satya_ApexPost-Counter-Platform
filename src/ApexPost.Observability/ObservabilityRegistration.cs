using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;

namespace ApexPost.Observability;

/// <summary>
/// The logging and telemetry setup shared by the API and the admin panel.
/// <list type="bullet">
/// <item>Serilog, configured from the <c>Serilog</c> section (levels, overrides
/// and sinks), enriched with the machine, the environment, the service name and
/// the request's log context, and masked by
/// <see cref="SensitiveDataMaskingEnricher"/>.</item>
/// <item>OpenTelemetry tracing (incoming ASP.NET Core requests, outgoing
/// HttpClient calls, plus what the caller adds, such as SQL) and metrics,
/// exported over OTLP only when <c>OTEL_EXPORTER_OTLP_ENDPOINT</c> is set.</item>
/// </list>
/// See OBSERVABILITY.md.
/// </summary>
public static class ObservabilityRegistration
{
	/// <summary>The standard OpenTelemetry setting that turns the OTLP export on.</summary>
	public const string OtlpEndpointKey = "OTEL_EXPORTER_OTLP_ENDPOINT";

	/// <summary>Adds Serilog and OpenTelemetry to the application.</summary>
	/// <param name="builder">The application builder.</param>
	/// <param name="serviceName">The service name in logs and traces, such as ApexPost.Api.</param>
	/// <param name="configureTracing">Extra trace sources, such as SQL or a custom ActivitySource.</param>
	/// <param name="configureMetrics">Extra meters, such as a custom Meter.</param>
	public static WebApplicationBuilder AddApexPostObservability(
		this WebApplicationBuilder builder,
		string serviceName,
		Action<TracerProviderBuilder>? configureTracing = null,
		Action<MeterProviderBuilder>? configureMetrics = null)
	{
		ArgumentNullException.ThrowIfNull(builder);
		ArgumentException.ThrowIfNullOrWhiteSpace(serviceName);

		// Serilog replaces the default providers. Providers registered later
		// (for example by tests) still receive every event (writeToProviders).
		builder.Logging.ClearProviders();
		builder.Services.AddSerilog(
			(services, logger) => logger
				.ReadFrom.Configuration(builder.Configuration)
				.ReadFrom.Services(services)
				.Enrich.FromLogContext()
				.Enrich.WithMachineName()
				.Enrich.WithEnvironmentName()
				.Enrich.WithProperty("Service", serviceName)
				// Last, so it also masks what the other enrichers added.
				.Enrich.With<SensitiveDataMaskingEnricher>(),
			writeToProviders: true);

		var telemetry = builder.Services.AddOpenTelemetry()
			.ConfigureResource(resource => resource.AddService(serviceName))
			.WithTracing(tracing =>
			{
				tracing
					.AddAspNetCoreInstrumentation(options => options.RecordException = true)
					.AddHttpClientInstrumentation();
				configureTracing?.Invoke(tracing);
			})
			.WithMetrics(metrics =>
			{
				metrics
					.AddAspNetCoreInstrumentation()
					.AddHttpClientInstrumentation();
				configureMetrics?.Invoke(metrics);
			});

		// Exported only when a collector is configured (the Aspire Dashboard
		// in the launch profiles), so tests and a plain run send nothing.
		if (!string.IsNullOrWhiteSpace(builder.Configuration[OtlpEndpointKey]))
			telemetry.UseOtlpExporter();

		return builder;
	}

	/// <summary>
	/// Logs one structured event per HTTP request (method, path, status code,
	/// elapsed time) with the trace ID as the correlation ID and the caller's
	/// staff or courier ID. The query string is not logged.
	/// </summary>
	/// <param name="app">The application.</param>
	public static IApplicationBuilder UseApexPostRequestLogging(this IApplicationBuilder app) =>
		app.UseSerilogRequestLogging(options =>
		{
			options.MessageTemplate =
				"HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0} ms";
			options.EnrichDiagnosticContext = (diagnostics, httpContext) =>
			{
				diagnostics.Set("CorrelationId", Activity.Current?.TraceId.ToString() ?? httpContext.TraceIdentifier);
				var userId = UserId(httpContext.User);
				if (userId is not null)
					diagnostics.Set("UserId", userId);
			};
		});

	// An identifier, never a name or other personal data: the API's courier
	// claim, or the subject (a staff ID) in the API's and the panel's tokens.
	private static string? UserId(ClaimsPrincipal user) =>
		user.Identity?.IsAuthenticated == true
			? user.FindFirst("courierId")?.Value
				?? user.FindFirst("sub")?.Value
				?? user.FindFirst(ClaimTypes.NameIdentifier)?.Value
			: null;
}
