using System.Collections.Concurrent;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ApexPost.VulnDemo.Tests;

// The demo app in Development, with test settings and every log message captured.
// Every test host gets a fictional test signing key (D4 makes one required at
// startup); a test can replace it, or set it to "" to test the refusal.
internal sealed class VulnDemoFactory(IReadOnlyDictionary<string, string?> settings) : WebApplicationFactory<Program>
{
	public const string TestSigningKey = "test-only-default-signing-key";

	public CapturedLogs Logs { get; } = new();

	protected override void ConfigureWebHost(IWebHostBuilder builder)
	{
		builder.UseEnvironment("Development");
		builder.UseSetting("VulnDemo:SigningKey", TestSigningKey);
		foreach (var (key, value) in settings)
			builder.UseSetting(key, value);
		builder.ConfigureServices(services => services.AddSingleton<ILoggerProvider>(Logs));
	}
}

internal sealed class CapturedLogs : ILoggerProvider
{
	private readonly ConcurrentQueue<string> _messages = new();

	public IReadOnlyCollection<string> Messages => _messages;

	public ILogger CreateLogger(string categoryName) => new Logger(_messages);

	public void Dispose()
	{
		// Nothing to release: the messages stay readable after the host stops.
	}

	private sealed class Logger(ConcurrentQueue<string> messages) : ILogger
	{
		public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

		public bool IsEnabled(LogLevel logLevel) => true;

		public void Log<TState>(
			LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
			messages.Enqueue(formatter(state, exception));
	}
}
