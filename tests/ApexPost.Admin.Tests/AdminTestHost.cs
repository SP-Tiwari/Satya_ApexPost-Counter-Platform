using System.Net;
using System.Text.RegularExpressions;
using ApexPost.Admin.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ApexPost.Admin.Tests;

// The admin panel host with its API replaced by a StubApi at the HTTP level,
// and a clock the test can move. A "browser" is an HttpClient on https (the
// session cookie is Secure and __Host- prefixed) that keeps cookies and does
// not follow redirects, so every redirect can be checked.
internal sealed class AdminFactory(StubApi api, TestClock? clock = null) : WebApplicationFactory<Program>
{
	public TestClock Clock { get; } = clock ?? new TestClock(DateTimeOffset.UtcNow);

	protected override void ConfigureWebHost(IWebHostBuilder builder)
	{
		builder.UseEnvironment("Development");
		builder.UseSetting(ApexPostApiRegistration.BaseUrlKey, StubApi.BaseUrl);
		builder.ConfigureTestServices(services =>
		{
			services.AddHttpClient(ApexPostApiRegistration.HttpClientName)
				.ConfigurePrimaryHttpMessageHandler(() => api)
				.SetHandlerLifetime(Timeout.InfiniteTimeSpan);
			services.Replace(ServiceDescriptor.Singleton<TimeProvider>(Clock));
		});
	}

	public HttpClient Browser() => CreateClient(new WebApplicationFactoryClientOptions
	{
		BaseAddress = new Uri("https://localhost"),
		AllowAutoRedirect = false,
		HandleCookies = true
	});
}

// A clock the test sets and moves forward.
internal sealed class TestClock(DateTimeOffset now) : TimeProvider
{
	private DateTimeOffset _now = now;

	public override DateTimeOffset GetUtcNow() => _now;

	public void Advance(TimeSpan by) => _now = _now.Add(by);
}

internal static partial class Browsing
{
	public const string Password = "test-password";

	// Opens the sign-in page, then posts the staff ID and password with the
	// page's antiforgery token, as a browser does.
	public static async Task<HttpResponseMessage> SignInAsync(
		this HttpClient browser,
		string staffId,
		string password = Password,
		string query = "")
	{
		var page = await browser.GetAsync($"/login{query}");
		Assert.Equal(HttpStatusCode.OK, page.StatusCode);
		var fields = HiddenFields(await page.Content.ReadAsStringAsync());
		fields["Input.StaffId"] = staffId;
		fields["Input.Password"] = password;
		return await browser.PostAsync($"/login{query}", new FormUrlEncodedContent(fields));
	}

	// Signs in through a stub answer with the given role, and checks the
	// sign-in succeeded.
	public static async Task SignInAsAsync(this HttpClient browser, StubApi api, string staffId, string role, DateTimeOffset expiresAtUtc)
	{
		api.On(HttpMethod.Post, "/api/v2/auth/token", HttpStatusCode.OK, StubApi.Token(staffId, role, expiresAtUtc));
		var response = await browser.SignInAsync(staffId);
		Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
	}

	// Posts a form on the given page: its hidden fields (the form name and the
	// antiforgery token) plus the given values.
	public static async Task<HttpResponseMessage> SubmitAsync(
		this HttpClient browser,
		string path,
		IReadOnlyDictionary<string, string> values)
	{
		var page = await browser.GetAsync(path);
		var fields = HiddenFields(await page.Content.ReadAsStringAsync());
		foreach (var (name, value) in values)
			fields[name] = value;
		return await browser.PostAsync(path, new FormUrlEncodedContent(fields));
	}

	// The hidden inputs of a page; the first value wins for a repeated name
	// (every form on a page carries the same antiforgery token).
	public static Dictionary<string, string> HiddenFields(string html)
	{
		var fields = new Dictionary<string, string>(StringComparer.Ordinal);
		foreach (Match input in HiddenInput().Matches(html))
		{
			var name = Attribute(input.Value, "name");
			if (name is not null && !fields.ContainsKey(name))
				fields[name] = WebUtility.HtmlDecode(Attribute(input.Value, "value") ?? string.Empty);
		}
		return fields;
	}

	public static string PathOf(this HttpResponseMessage response) =>
		response.Headers.Location is { } location
			? location.IsAbsoluteUri ? location.PathAndQuery : location.OriginalString
			: string.Empty;

	private static string? Attribute(string tag, string name)
	{
		var match = Regex.Match(tag, $@"\b{name}=""([^""]*)""");
		return match.Success ? match.Groups[1].Value : null;
	}

	[GeneratedRegex(@"<input\b[^>]*\btype=""hidden""[^>]*>")]
	private static partial Regex HiddenInput();
}
