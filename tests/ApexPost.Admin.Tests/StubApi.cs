using System.Collections.Concurrent;
using System.Net;
using System.Text;
using System.Text.Json;

namespace ApexPost.Admin.Tests;

// The ApexPost API as the admin panel sees it over HTTP: the panel's real
// generated client, token handler and error handling run, and only the
// network answer is canned. Each answer is chosen by method and path; every
// request is recorded with its Authorization header and body, so a test can
// check exactly what the panel sent.
internal sealed class StubApi : HttpMessageHandler
{
	public const string BaseUrl = "https://api.apexpost.test/";

	private readonly ConcurrentDictionary<string, Func<RecordedRequest, HttpResponseMessage>> _answers = new();
	private readonly ConcurrentQueue<RecordedRequest> _requests = new();

	public IReadOnlyList<RecordedRequest> Requests => [.. _requests];

	public StubApi On(HttpMethod method, string path, Func<RecordedRequest, HttpResponseMessage> answer)
	{
		_answers[Key(method.Method, path)] = answer;
		return this;
	}

	public StubApi On(HttpMethod method, string path, HttpStatusCode status, object? body = null) =>
		On(method, path, _ => Json(status, body));

	public RecordedRequest Single(HttpMethod method, string path) =>
		Assert.Single(_requests, request => request.Method == method.Method && request.Path == path);

	protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
	{
		var recorded = new RecordedRequest(
			request.Method.Method,
			request.RequestUri!.AbsolutePath,
			request.RequestUri.Query,
			request.Headers.Authorization?.ToString(),
			request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken));
		_requests.Enqueue(recorded);
		return _answers.TryGetValue(Key(recorded.Method, recorded.Path), out var answer)
			? answer(recorded)
			: Problem(HttpStatusCode.NotImplemented, $"No stub for {recorded.Method} {recorded.Path}.");
	}

	public static HttpResponseMessage Json(HttpStatusCode status, object? body) =>
		new(status)
		{
			Content = body is null ? null : new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json")
		};

	public static HttpResponseMessage Problem(HttpStatusCode status, string title, string? detail = null) =>
		new(status)
		{
			Content = new StringContent(
				JsonSerializer.Serialize(new { type = "about:blank", title, status = (int)status, detail }),
				Encoding.UTF8,
				"application/problem+json")
		};

	public static HttpResponseMessage Validation(params (string Field, string Message)[] errors) =>
		new(HttpStatusCode.BadRequest)
		{
			Content = new StringContent(
				JsonSerializer.Serialize(new
				{
					type = "https://tools.ietf.org/html/rfc9110#section-15.5.1",
					title = "One or more validation errors occurred.",
					status = 400,
					errors = errors.ToDictionary(error => error.Field, error => new[] { error.Message })
				}),
				Encoding.UTF8,
				"application/problem+json")
		};

	// A version 2 shipment as the API returns it.
	public static object Shipment(
		string trackingNumber,
		string status = "Created",
		string name = "DEMO Recipient",
		string city = "Pune") =>
		new
		{
			trackingNumber,
			recipient = new { name, phone = "+919876543210", address = "1 Demo Street", city },
			weightKg = 2.5m,
			status,
			latestScan = (object?)null
		};

	public static object Page(int page, int totalCount, params object[] items) =>
		new { items, page, pageSize = 20, totalCount };

	public static object Token(string staffId, string role, DateTimeOffset expiresAtUtc) =>
		new
		{
			accessToken = $"token-for-{staffId}",
			tokenType = "Bearer",
			expiresAtUtc,
			staffId,
			name = $"TEST {staffId}",
			role,
			staffRole = role == "Admin" ? "Administrator" : "CounterClerk"
		};

	private static string Key(string method, string path) => $"{method} {path}";
}

internal sealed record RecordedRequest(string Method, string Path, string Query, string? Authorization, string? Body);
