using System.Net;
using System.Text.Json;

namespace ApexPost.Admin.Tests;

// B1: staff sign-in through the API, the session cookie, protected pages,
// token expiry and sign-out.
public sealed class AuthenticationTests : IDisposable
{
	private readonly StubApi _api = new();
	private readonly AdminFactory _factory;

	public AuthenticationTests() => _factory = new AdminFactory(_api);

	public void Dispose() => _factory.Dispose();

	private DateTimeOffset InOneHour => _factory.Clock.GetUtcNow().AddHours(1);

	[Theory]
	[InlineData("/")]
	[InlineData("/shipments")]
	[InlineData("/shipments/APX-00000001")]
	[InlineData("/shipments/new")]
	[InlineData("/shipments/APX-00000001/edit")]
	public async Task ProtectedPage_WhenSignedOut_RedirectsToSignIn_WithTheReturnUrl(string path)
	{
		var response = await _factory.Browser().GetAsync(path);

		Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
		Assert.Equal($"/login?ReturnUrl={Uri.EscapeDataString(path)}", response.PathOf());
		Assert.Empty(_api.Requests);
	}

	[Fact]
	public async Task SignIn_WithValidCredentials_IssuesTheSecureSessionCookie_AndReturnsToTheRequestedPage()
	{
		_api.On(HttpMethod.Post, "/api/v2/auth/token", HttpStatusCode.OK, StubApi.Token("demo-staff-04", "Admin", InOneHour));

		var response = await _factory.Browser().SignInAsync("demo-staff-04", query: "?ReturnUrl=%2Fshipments");

		Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
		Assert.Equal("/shipments", response.PathOf());
		var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"), value => value.StartsWith("__Host-ApexPostAdmin=", StringComparison.Ordinal));
		Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
		Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
		Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
		Assert.Contains("path=/", cookie, StringComparison.OrdinalIgnoreCase);
		// The cookie is encrypted: the token is not readable in it.
		Assert.DoesNotContain("token-for-demo-staff-04", cookie, StringComparison.Ordinal);

		var signIn = _api.Single(HttpMethod.Post, "/api/v2/auth/token");
		Assert.Null(signIn.Authorization);
		using var body = JsonDocument.Parse(signIn.Body!);
		Assert.Equal("demo-staff-04", body.RootElement.GetProperty("staffId").GetString());
		Assert.Equal(Browsing.Password, body.RootElement.GetProperty("password").GetString());
	}

	[Fact]
	public async Task SignIn_RefusedByTheApi_ShowsAGenericError_WithoutACookie_OrThePassword()
	{
		_api.On(HttpMethod.Post, "/api/v2/auth/token", _ => StubApi.Problem(HttpStatusCode.Unauthorized, "The staff ID or password is incorrect."));

		var response = await _factory.Browser().SignInAsync("demo-staff-04", "wrong-secret-value");

		Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
		var html = await response.Content.ReadAsStringAsync();
		Assert.Contains("The staff ID or password is incorrect.", html, StringComparison.Ordinal);
		Assert.DoesNotContain("wrong-secret-value", html, StringComparison.Ordinal);
		Assert.False(response.Headers.TryGetValues("Set-Cookie", out var cookies)
			&& cookies.Any(cookie => cookie.StartsWith("__Host-ApexPostAdmin=", StringComparison.Ordinal)));
	}

	[Fact]
	public async Task SignIn_WithAnEmptyForm_IsCheckedByThePanel_WithoutCallingTheApi()
	{
		var response = await _factory.Browser().SignInAsync(string.Empty, string.Empty);

		Assert.Equal(HttpStatusCode.OK, response.StatusCode);
		var html = await response.Content.ReadAsStringAsync();
		Assert.Contains("Enter your staff ID.", html, StringComparison.Ordinal);
		Assert.Contains("Enter your password.", html, StringComparison.Ordinal);
		Assert.Empty(_api.Requests);
	}

	[Fact]
	public async Task SignIn_AboveTheApisRateLimit_ShowsTheApisMessage()
	{
		_api.On(HttpMethod.Post, "/api/v2/auth/token", _ => StubApi.Problem(HttpStatusCode.TooManyRequests, "Too many sign-in attempts. Please try again later."));

		var response = await _factory.Browser().SignInAsync("demo-staff-04");

		Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
		Assert.Contains("Too many sign-in attempts. Please try again later.", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
	}

	[Fact]
	public async Task SignIn_WhenTheApiCannotBeReached_SaysSo()
	{
		_api.On(HttpMethod.Post, "/api/v2/auth/token", _ => throw new HttpRequestException("Connection refused"));

		var response = await _factory.Browser().SignInAsync("demo-staff-04");

		Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
		Assert.Contains("cannot be reached", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
	}

	// CSRF: a sign-in posted without the page's antiforgery token is refused.
	[Fact]
	public async Task SignIn_WithoutTheAntiforgeryToken_IsRefused()
	{
		var response = await _factory.Browser().PostAsync("/login", new FormUrlEncodedContent(new Dictionary<string, string>
		{
			["_handler"] = "login",
			["Input.StaffId"] = "demo-staff-04",
			["Input.Password"] = Browsing.Password
		}));

		Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
		Assert.Empty(_api.Requests);
	}

	// The sign-in never redirects to another site.
	[Theory]
	[InlineData("https://attacker.example/")]
	[InlineData("//attacker.example/")]
	[InlineData("/\\attacker.example/")]
	public async Task SignIn_WithAReturnUrlToAnotherSite_GoesToTheDashboard(string returnUrl)
	{
		_api.On(HttpMethod.Post, "/api/v2/auth/token", HttpStatusCode.OK, StubApi.Token("demo-staff-04", "Admin", InOneHour));

		var response = await _factory.Browser().SignInAsync("demo-staff-04", query: $"?ReturnUrl={Uri.EscapeDataString(returnUrl)}");

		Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
		Assert.Equal("/", response.PathOf());
	}

	// A signed-in user is not given a sign-in form whose token could go stale.
	[Theory]
	[InlineData("?ReturnUrl=%2Fshipments", "/shipments")]
	[InlineData("?ReturnUrl=https%3A%2F%2Fattacker.example%2F", "/")]
	[InlineData("", "/")]
	public async Task SignInPage_WhenAlreadySignedIn_GoesToTheSafeReturnUrl(string query, string expected)
	{
		var browser = _factory.Browser();
		await browser.SignInAsAsync(_api, "demo-staff-04", "Admin", InOneHour);

		var response = await browser.GetAsync($"/login{query}");

		Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
		Assert.Equal(expected, response.PathOf());
	}

	// The reported case: a sign-in page left open in one tab while the user
	// signed in in another. Its token belongs to the signed-out visitor, so it
	// is never processed; the user, already signed in, goes on to the page.
	[Fact]
	public async Task StaleSignInForm_PostedAfterSigningInElsewhere_GoesOnWithoutSigningInAgain()
	{
		var browser = _factory.Browser();
		var staleTab = Browsing.HiddenFields(await (await browser.GetAsync("/login?ReturnUrl=%2Fshipments")).Content.ReadAsStringAsync());
		await browser.SignInAsAsync(_api, "demo-staff-04", "Admin", InOneHour);
		staleTab["Input.StaffId"] = "demo-staff-04";
		staleTab["Input.Password"] = Browsing.Password;

		var response = await browser.PostAsync("/login?ReturnUrl=%2Fshipments", new FormUrlEncodedContent(staleTab));

		Assert.Equal(HttpStatusCode.SeeOther, response.StatusCode);
		Assert.Equal("/shipments", response.PathOf());
		Assert.Single(_api.Requests, request => request.Path == "/api/v2/auth/token");
	}

	// A signed-out visitor's stale form (its token no longer matches the
	// cookie) is never processed; the visitor is asked to sign in again.
	[Fact]
	public async Task StaleSignInForm_WhenSignedOut_AsksToSignInAgain_WithoutCallingTheApi()
	{
		var browser = _factory.Browser();
		await browser.GetAsync("/login");
		var otherBrowser = Browsing.HiddenFields(await (await _factory.Browser().GetAsync("/login")).Content.ReadAsStringAsync());
		otherBrowser["Input.StaffId"] = "demo-staff-04";
		otherBrowser["Input.Password"] = Browsing.Password;

		var response = await browser.PostAsync("/login?ReturnUrl=%2Fshipments", new FormUrlEncodedContent(otherBrowser));

		Assert.Equal(HttpStatusCode.SeeOther, response.StatusCode);
		Assert.Equal("/login?reason=form-expired&ReturnUrl=%2Fshipments", response.PathOf());
		Assert.Empty(_api.Requests);
		var page = await browser.GetAsync(response.PathOf());
		Assert.Contains("The sign-in form expired. Please sign in again.", await page.Content.ReadAsStringAsync(), StringComparison.Ordinal);
		// Still signed out: a protected page sends the visitor to sign in.
		Assert.Equal(HttpStatusCode.Redirect, (await browser.GetAsync("/shipments")).StatusCode);
	}

	// CSRF: a cross-site post never carries the panel's SameSite=Strict
	// antiforgery cookie, so even a real token from elsewhere is refused with
	// 400, exactly as a post without any token.
	[Fact]
	public async Task SignIn_WithATokenButWithoutTheAntiforgeryCookie_IsRefused()
	{
		var copied = Browsing.HiddenFields(await (await _factory.Browser().GetAsync("/login")).Content.ReadAsStringAsync());
		copied["Input.StaffId"] = "demo-staff-04";
		copied["Input.Password"] = Browsing.Password;

		var response = await _factory.Browser().PostAsync("/login", new FormUrlEncodedContent(copied));

		Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
		Assert.Empty(_api.Requests);
	}

	// A forged or tampered token is never processed either, and the redirect
	// back to the sign-in page keeps only a safe return address.
	[Theory]
	[InlineData("%2F%2Fattacker.example%2F")]
	[InlineData("https%3A%2F%2Fattacker.example%2F")]
	public async Task SignIn_WithAnInvalidToken_IsNeverProcessed_AndKeepsOnlyASafeReturnUrl(string returnUrl)
	{
		var browser = _factory.Browser();
		var fields = Browsing.HiddenFields(await (await browser.GetAsync("/login")).Content.ReadAsStringAsync());
		fields["__RequestVerificationToken"] = "not-a-valid-token";
		fields["Input.StaffId"] = "demo-staff-04";
		fields["Input.Password"] = Browsing.Password;

		var response = await browser.PostAsync($"/login?ReturnUrl={returnUrl}", new FormUrlEncodedContent(fields));

		Assert.Equal(HttpStatusCode.SeeOther, response.StatusCode);
		Assert.Equal("/login?reason=form-expired&ReturnUrl=%2F", response.PathOf());
		Assert.Empty(_api.Requests);
		Assert.DoesNotContain(response.Headers, header => header.Key == "Set-Cookie" && header.Value.Any(value => value.StartsWith("__Host-ApexPostAdmin=", StringComparison.Ordinal)));
	}

	// Each signed-in user's API calls carry that user's own token.
	[Fact]
	public async Task ApiCalls_CarryTheSignedInUsersOwnToken()
	{
		_api.On(HttpMethod.Get, "/api/v2/shipments", HttpStatusCode.OK, StubApi.Page(1, 0));
		var admin = _factory.Browser();
		var clerk = _factory.Browser();
		await admin.SignInAsAsync(_api, "demo-staff-04", "Admin", InOneHour);
		await clerk.SignInAsAsync(_api, "demo-staff-01", "Staff", InOneHour);

		await admin.GetAsync("/shipments");
		var adminCall = _api.Requests[^1];
		await clerk.GetAsync("/shipments");
		var clerkCall = _api.Requests[^1];

		Assert.Equal("Bearer token-for-demo-staff-04", adminCall.Authorization);
		Assert.Equal("Bearer token-for-demo-staff-01", clerkCall.Authorization);
	}

	// The session lives as long as the API token: once it has expired, the
	// next request is signed out before any page calls the API.
	[Fact]
	public async Task Session_AfterTheTokenExpires_IsSignedOut_OnTheNextRequest()
	{
		var browser = _factory.Browser();
		await browser.SignInAsAsync(_api, "demo-staff-04", "Admin", InOneHour);
		_api.On(HttpMethod.Get, "/api/v2/shipments", HttpStatusCode.OK, StubApi.Page(1, 0));
		Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/shipments")).StatusCode);
		var callsBefore = _api.Requests.Count;

		_factory.Clock.Advance(TimeSpan.FromMinutes(61));
		var response = await browser.GetAsync("/shipments");

		Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
		Assert.StartsWith("/login?ReturnUrl=", response.PathOf(), StringComparison.Ordinal);
		Assert.Equal(callsBefore, _api.Requests.Count);
	}

	// The API refusing the token (expired or revoked there) ends the session
	// too: the cookie is removed and the user is sent to sign in again.
	[Fact]
	public async Task ApiRefusingTheToken_EndsTheSession_AndAsksToSignInAgain()
	{
		var browser = _factory.Browser();
		await browser.SignInAsAsync(_api, "demo-staff-04", "Admin", InOneHour);
		_api.On(HttpMethod.Get, "/api/v2/shipments", _ => StubApi.Problem(HttpStatusCode.Unauthorized, "Unauthorized"));

		var response = await browser.GetAsync("/shipments?status=Created");

		Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
		Assert.Equal($"/login?reason=expired&ReturnUrl={Uri.EscapeDataString("/shipments?status=Created")}", response.PathOf());
		Assert.Contains(response.Headers.GetValues("Set-Cookie"), cookie =>
			cookie.StartsWith("__Host-ApexPostAdmin=;", StringComparison.Ordinal));
		var login = await browser.GetAsync(response.PathOf());
		Assert.Contains("Your session has expired. Please sign in again.", await login.Content.ReadAsStringAsync(), StringComparison.Ordinal);
	}

	[Fact]
	public async Task SignOut_RemovesTheSession()
	{
		var browser = _factory.Browser();
		await browser.SignInAsAsync(_api, "demo-staff-04", "Admin", InOneHour);
		_api.On(HttpMethod.Get, "/api/v2/shipments", HttpStatusCode.OK, StubApi.Page(1, 0));
		var page = await browser.GetAsync("/shipments");
		var token = Browsing.HiddenFields(await page.Content.ReadAsStringAsync())["__RequestVerificationToken"];

		var response = await browser.PostAsync("/logout", new FormUrlEncodedContent(new Dictionary<string, string>
		{
			["__RequestVerificationToken"] = token
		}));

		Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
		Assert.Equal("/login?reason=signed-out", response.PathOf());
		Assert.Equal(HttpStatusCode.Redirect, (await browser.GetAsync("/shipments")).StatusCode);
	}

	// CSRF: another site cannot sign a user out, neither with a form post
	// lacking the token nor with a link or an image (GET).
	[Fact]
	public async Task SignOut_WithoutTheAntiforgeryToken_OrByGet_DoesNotSignOut()
	{
		var browser = _factory.Browser();
		await browser.SignInAsAsync(_api, "demo-staff-04", "Admin", InOneHour);
		_api.On(HttpMethod.Get, "/api/v2/shipments", HttpStatusCode.OK, StubApi.Page(1, 0));

		var forged = await browser.PostAsync("/logout", new FormUrlEncodedContent(new Dictionary<string, string>()));
		var byLink = await browser.GetAsync("/logout");

		Assert.Equal(HttpStatusCode.BadRequest, forged.StatusCode);
		Assert.NotEqual(HttpStatusCode.Redirect, byLink.StatusCode);
		Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/shipments")).StatusCode);
	}
}
