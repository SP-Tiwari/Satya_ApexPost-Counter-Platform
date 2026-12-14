using System.Net;
using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;

namespace ApexPost.Web.IntegrationTests;

// Week 6 security validation of the counter web app (cookie authentication):
// CSRF, XSS and CORS, checked against the real pipeline. The values are fictional.
public sealed class SecurityValidationTests : IAsyncLifetime
{
	private const string AllowedOrigin = "https://tracking.example.test";
	private string _rootDirectory = null!;
	private WebApplicationFactory<Program> _factory = null!;

	public Task InitializeAsync()
	{
		_rootDirectory = Path.Combine(Path.GetTempPath(), $"ApexPost-SecurityValidation-{Guid.NewGuid():N}");
		Directory.CreateDirectory(_rootDirectory);
		_factory = WithSettings(("ParcelTracking:AllowedOrigins:0", AllowedOrigin));
		return Task.CompletedTask;
	}

	public async Task DisposeAsync()
	{
		await _factory.DisposeAsync();
		if (Directory.Exists(_rootDirectory))
			Directory.Delete(_rootDirectory, recursive: true);
	}

	// CSRF: the session is a cookie, which a browser attaches to cross-site
	// requests, so every action that can change state must validate the
	// antiforgery token. A new POST action without it fails this test.
	[Fact]
	public void Csrf_EveryStateChangingActionValidatesTheAntiforgeryToken()
	{
		var stateChanging = typeof(Program).Assembly.GetTypes()
			.Where(type => typeof(ControllerBase).IsAssignableFrom(type) && !type.IsAbstract)
			.SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
				.Select(method => (Type: type, Method: method)))
			.Where(action => action.Method.GetCustomAttributes().OfType<IActionHttpMethodProvider>()
				.SelectMany(provider => provider.HttpMethods)
				.Any(verb => verb is not ("GET" or "HEAD" or "OPTIONS")))
			.ToArray();

		var unprotected = stateChanging
			.Where(action =>
				!action.Method.IsDefined(typeof(ValidateAntiForgeryTokenAttribute), inherit: true) &&
				!action.Type.IsDefined(typeof(ValidateAntiForgeryTokenAttribute), inherit: true))
			.Select(action => $"{action.Type.Name}.{action.Method.Name}")
			.ToArray();
		var ignored = stateChanging
			.Where(action => action.Method.IsDefined(typeof(IgnoreAntiforgeryTokenAttribute), inherit: true))
			.Select(action => $"{action.Type.Name}.{action.Method.Name}")
			.ToArray();

		Assert.True(stateChanging.Length >= 11, $"Expected the 11 known POST actions, found {stateChanging.Length}.");
		Assert.Empty(unprotected);
		Assert.Empty(ignored);
	}

	// XSS: the sign-in page writes the submitted staff ID back into the form after
	// a failed sign-in. The tag helper encodes it for the attribute, so a payload
	// that tries to close the attribute and open a script stays text.
	[Fact]
	public async Task Xss_SignInRedisplay_EncodesTheSubmittedStaffId()
	{
		const string payload = "\"><script>alert('xss')</script>";
		using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
		var form = await client.GetStringAsync("/Account/SignIn");
		var token = HtmlPatterns.AntiforgeryToken().Match(form).Groups[1].Value;

		var response = await client.PostAsync("/Account/SignIn", new FormUrlEncodedContent(
		[
			new KeyValuePair<string, string>("__RequestVerificationToken", token),
			new KeyValuePair<string, string>("StaffId", payload),
			new KeyValuePair<string, string>("Password", "not-a-real-password")
		]));
		var html = await response.Content.ReadAsStringAsync();

		// A refused sign-in redisplays the form with 401 (AccountController).
		Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
		Assert.Contains("name=\"StaffId\"", html, StringComparison.Ordinal);
		Assert.DoesNotContain("<script>alert", html, StringComparison.OrdinalIgnoreCase);
		Assert.Contains("&quot;&gt;&lt;script&gt;alert(", html, StringComparison.Ordinal);
	}

	// CORS: startup refuses a wildcard or any origin that is not exact, so the
	// policy can never become "any origin".
	[Theory]
	[InlineData("*")]
	[InlineData("https://*.example.test")]
	[InlineData("https://tracking.example.test/widget")]
	public void Cors_StartupRefusesAnOriginThatIsNotExact(string origin)
	{
		using var factory = WithSettings(("ParcelTracking:AllowedOrigins:0", origin));

		var exception = Assert.ThrowsAny<Exception>(() => factory.CreateClient());

		Assert.Contains(Chain(exception), inner => inner is InvalidOperationException
			&& inner.Message.Contains("ParcelTracking:AllowedOrigins", StringComparison.Ordinal));
	}

	// CORS: even the configured origin is never given credentials, so a page that
	// needs the staff cookie cannot be read from another site.
	[Fact]
	public async Task Cors_ConfiguredOrigin_GetsNoCredentialsOnACookieProtectedPage()
	{
		using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
		using var request = new HttpRequestMessage(HttpMethod.Get, "/Transactions");
		request.Headers.Add("Origin", AllowedOrigin);

		var response = await client.SendAsync(request);

		Assert.False(response.Headers.Contains("Access-Control-Allow-Credentials"));
	}

	// CORS: a preflight for a state-changing method is not approved, even for the
	// configured origin (the policy allows GET only).
	[Fact]
	public async Task Cors_PreflightForPost_IsNotApproved()
	{
		using var client = _factory.CreateClient();
		using var request = new HttpRequestMessage(HttpMethod.Options, "/Transactions/Create");
		request.Headers.Add("Origin", AllowedOrigin);
		request.Headers.Add("Access-Control-Request-Method", HttpMethod.Post.Method);

		var response = await client.SendAsync(request);

		var allowedMethods = response.Headers.TryGetValues("Access-Control-Allow-Methods", out var methods)
			? string.Join(',', methods)
			: string.Empty;
		Assert.DoesNotContain("POST", allowedMethods, StringComparison.OrdinalIgnoreCase);
		Assert.False(response.Headers.Contains("Access-Control-Allow-Credentials"));
	}

	private WebApplicationFactory<Program> WithSettings(params (string Key, string Value)[] settings) =>
		new ApexPostWebApplicationFactory().WithWebHostBuilder(builder =>
		{
			builder.UseSetting("Storage:Directory", Path.Combine(_rootDirectory, "data"));
			builder.UseSetting("Authentication:CredentialFile", Path.Combine(_rootDirectory, "credentials.json"));
			foreach (var (key, value) in settings)
				builder.UseSetting(key, value);
		});

	private static IEnumerable<Exception> Chain(Exception exception)
	{
		for (Exception? current = exception; current is not null; current = current.InnerException)
		{
			yield return current;
			if (current is AggregateException aggregate)
			{
				foreach (var inner in aggregate.InnerExceptions.SelectMany(Chain))
					yield return inner;
			}
		}
	}
}
