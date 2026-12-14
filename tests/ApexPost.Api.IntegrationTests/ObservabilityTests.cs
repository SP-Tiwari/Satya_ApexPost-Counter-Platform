using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Net;
using System.Net.Http.Json;
using ApexPost.Api.Observability;
using ApexPost.Observability;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ILogger = Microsoft.Extensions.Logging.ILogger;
using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace ApexPost.Api.IntegrationTests;

// Week 6 A5 (OBSERVABILITY.md): sensitive data never reaches a log sink, every
// request is logged as one structured event with a correlation ID, and the
// scan upload records its custom span and metric.
public sealed class ObservabilityTests : IDisposable
{
	private const string Secret = "fictional-secret-value-123";

	private readonly ApiFactory _factory = new();

	public void Dispose() => _factory.Dispose();

	[Theory]
	[InlineData("Password", true)]
	[InlineData("accessToken", true)]
	[InlineData("ApiKey", true)]
	[InlineData("api_key", true)]
	[InlineData("Authorization", true)]
	[InlineData("RecipientPhone", true)]
	[InlineData("RecipientName", true)]
	[InlineData("Email", true)]
	[InlineData("StaffId", false)]
	[InlineData("TrackingNumber", false)]
	[InlineData("RecipientCity", false)]
	[InlineData("StatusCode", false)]
	public void IsSensitive_RecognisesSecretsAndPersonalData(string name, bool expected) =>
		Assert.Equal(expected, SensitiveDataMaskingEnricher.IsSensitive(name));

	[Fact]
	public void MaskingEnricher_MasksPropertiesDestructuredObjectsAndDictionaries()
	{
		var sink = new CollectingSink();
		using var logger = new LoggerConfiguration()
			.Enrich.With<SensitiveDataMaskingEnricher>()
			.WriteTo.Sink(sink)
			.CreateLogger();

		logger.Information("Sign-in for {StaffId} with {Password}", "demo-staff-04", Secret);
		logger.Information("Request {@Request}", new { StaffId = "demo-staff-04", AccessToken = Secret, Recipient = new { RecipientPhone = Secret, RecipientCity = "Pune" } });
		logger.Information("Headers {@Headers}", new Dictionary<string, string> { ["Authorization"] = $"Bearer {Secret}", ["Accept"] = "application/json" });

		var text = string.Join("\n", sink.Events.Select(e => e.RenderMessage() + " " + string.Join(";", e.Properties.Select(p => $"{p.Key}={p.Value}"))));
		Assert.DoesNotContain(Secret, text, StringComparison.Ordinal);
		Assert.Contains("demo-staff-04", text, StringComparison.Ordinal);
		Assert.Contains("Pune", text, StringComparison.Ordinal);
		Assert.Contains("application/json", text, StringComparison.Ordinal);
		Assert.Contains(SensitiveDataMaskingEnricher.Mask, sink.Events[0].RenderMessage(), StringComparison.Ordinal);
	}

	// End to end through the API's real Serilog pipeline: a refused sign-in
	// logs the staff ID and a structured request event, never the password.
	[Fact]
	public async Task FailedSignIn_IsLoggedWithItsStaffIdAndCorrelationId_ButNeverThePassword()
	{
		var logs = new CapturingLoggerProvider();
		using var factory = _factory.WithWebHostBuilder(builder =>
			builder.ConfigureTestServices(services => services.AddSingleton<ILoggerProvider>(logs)));

		var response = await factory.CreateClient().WithToken(null)
			.PostAsJsonAsync("/api/v2/auth/token", new { staffId = "no-such-staff", password = Secret });

		Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
		var entries = logs.Entries.ToArray();
		Assert.DoesNotContain(entries, entry => entry.Text.Contains(Secret, StringComparison.Ordinal));
		Assert.Contains(entries, entry => entry.Text.Contains("no-such-staff", StringComparison.Ordinal));
		var request = Assert.Single(entries, entry =>
			entry.Properties.GetValueOrDefault("RequestPath") == "/api/v2/auth/token"
			&& entry.Properties.GetValueOrDefault("StatusCode") == "401");
		Assert.Equal("POST", request.Properties["RequestMethod"]);
		Assert.Matches("^[0-9a-f]{32}$", request.Properties["CorrelationId"]);
		Assert.True(request.Properties.ContainsKey("Elapsed"));
	}

	[Fact]
	public async Task ScanUpload_RecordsTheCustomSpanAndTheScansUploadedMetric()
	{
		var spans = new ConcurrentBag<Activity>();
		using var activities = new ActivityListener
		{
			ShouldListenTo = source => source.Name == ApiTelemetry.Name,
			Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
			ActivityStopped = spans.Add
		};
		ActivitySource.AddActivityListener(activities);
		var accepted = 0L;
		using var meters = new MeterListener
		{
			InstrumentPublished = (instrument, listener) =>
			{
				if (instrument.Name == ApiTelemetry.ScansUploadedMetric)
					listener.EnableMeasurementEvents(instrument);
			}
		};
		meters.SetMeasurementEventCallback<long>((_, value, tags, _) =>
		{
			foreach (var tag in tags)
			{
				if (tag is { Key: "outcome", Value: "accepted" })
					Interlocked.Add(ref accepted, value);
			}
		});
		meters.Start();
		const string trackingNumber = "APX-55500001";
		var client = _factory.CreateClient().WithToken(TestTokens.CourierAndAdmin);
		await client.CreateAsync(trackingNumber);

		var upload = await client.PostAsJsonAsync(
			Api.Scans(trackingNumber),
			new { scans = new[] { Api.Scan(Api.NewScanId(), trackingNumber, DateTimeOffset.UtcNow.AddMinutes(-5)) } });

		Assert.Equal(HttpStatusCode.OK, upload.StatusCode);
		var span = Assert.Single(spans, activity => activity.OperationName == ApiTelemetry.ScanUploadActivity
			&& Equals(activity.GetTagItem("apexpost.tracking_number"), trackingNumber));
		Assert.Equal(1, span.GetTagItem("apexpost.scan.accepted"));
		Assert.Equal(1, span.GetTagItem("apexpost.scan.batch_size"));
		Assert.True(Interlocked.Read(ref accepted) >= 1);
	}

	private sealed class CollectingSink : ILogEventSink
	{
		public List<LogEvent> Events { get; } = [];

		public void Emit(LogEvent logEvent) => Events.Add(logEvent);
	}

	private sealed record LogEntry(string Text, IReadOnlyDictionary<string, string> Properties);

	// Receives what Serilog forwards to the Microsoft.Extensions.Logging
	// providers (writeToProviders), after the masking enricher has run.
	private sealed class CapturingLoggerProvider : ILoggerProvider
	{
		public ConcurrentQueue<LogEntry> Entries { get; } = new();

		public ILogger CreateLogger(string categoryName) => new CapturingLogger(Entries);

		public void Dispose()
		{
		}

		private sealed class CapturingLogger(ConcurrentQueue<LogEntry> entries) : ILogger
		{
			public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

			public bool IsEnabled(LogLevel logLevel) => true;

			public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
			{
				var properties = state is IEnumerable<KeyValuePair<string, object?>> pairs
					? pairs.GroupBy(pair => pair.Key).ToDictionary(group => group.Key, group => group.First().Value?.ToString() ?? string.Empty)
					: [];
				entries.Enqueue(new LogEntry(formatter(state, exception) + " " + string.Join(";", properties.Select(p => $"{p.Key}={p.Value}")), properties));
			}
		}
	}
}
