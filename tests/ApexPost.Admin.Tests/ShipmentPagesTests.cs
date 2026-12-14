using System.Net;
using System.Text.Json;

namespace ApexPost.Admin.Tests;

// B1 roles, B2 create, read, update and delete against the API, and B3 the
// handling of each API error, page by page. Every API call goes through the
// real generated client to the StubApi.
public sealed class ShipmentPagesTests : IDisposable
{
	private const string Tracking = "APX-00000042";
	private const string ShipmentPath = "/api/v2/shipments/" + Tracking;

	private readonly StubApi _api = new();
	private readonly AdminFactory _factory;

	public ShipmentPagesTests() => _factory = new AdminFactory(_api);

	public void Dispose() => _factory.Dispose();

	private async Task<HttpClient> SignedInAsync(string role)
	{
		var browser = _factory.Browser();
		await browser.SignInAsAsync(_api, role == "Admin" ? "demo-staff-04" : "demo-staff-01", role, _factory.Clock.GetUtcNow().AddHours(1));
		return browser;
	}

	// ---- Read: dashboard, list, details and scans ----

	[Fact]
	public async Task Dashboard_CountsShipmentsPerStatus_WithTheListEndpoint()
	{
		_api.On(HttpMethod.Get, "/api/v2/shipments", request => StubApi.Json(HttpStatusCode.OK,
			StubApi.Page(1, request.Query.Contains("Status=InTransit", StringComparison.Ordinal) ? 3 : 7)));
		var browser = await SignedInAsync("Staff");

		var html = await (await browser.GetAsync("/")).Content.ReadAsStringAsync();

		Assert.Contains("data-testid=\"status-counts\"", html, StringComparison.Ordinal);
		Assert.Contains("data-testid=\"read-only-notice\"", html, StringComparison.Ordinal);
		Assert.Equal(7, _api.Requests.Count(request => request.Path == "/api/v2/shipments"));
		Assert.All(_api.Requests.Where(request => request.Path == "/api/v2/shipments"),
			request => Assert.Contains("PageSize=1", request.Query, StringComparison.Ordinal));
	}

	[Fact]
	public async Task List_ShowsTheApisPage_AndPassesTheFiltersAndPageToTheApi()
	{
		_api.On(HttpMethod.Get, "/api/v2/shipments", HttpStatusCode.OK,
			StubApi.Page(2, 41, StubApi.Shipment(Tracking, "InTransit", city: "Pune")));
		var browser = await SignedInAsync("Staff");

		var response = await browser.GetAsync("/shipments?status=InTransit&city=%20Pune%20&page=2");

		Assert.Equal(HttpStatusCode.OK, response.StatusCode);
		var html = await response.Content.ReadAsStringAsync();
		Assert.Contains(Tracking, html, StringComparison.Ordinal);
		Assert.Contains("Page 2 of 3 · 41 shipments", html, StringComparison.Ordinal);
		var query = _api.Single(HttpMethod.Get, "/api/v2/shipments").Query;
		Assert.Contains("Page=2", query, StringComparison.Ordinal);
		Assert.Contains("PageSize=20", query, StringComparison.Ordinal);
		Assert.Contains("Status=InTransit", query, StringComparison.Ordinal);
		Assert.Contains("City=Pune", query, StringComparison.Ordinal);
	}

	[Fact]
	public async Task List_WithAnUnknownStatus_ListsAllStatuses()
	{
		_api.On(HttpMethod.Get, "/api/v2/shipments", HttpStatusCode.OK, StubApi.Page(1, 0));
		var browser = await SignedInAsync("Staff");

		var html = await (await browser.GetAsync("/shipments?status=NotAStatus&page=-4")).Content.ReadAsStringAsync();

		Assert.Contains("No shipments match these filters.", html, StringComparison.Ordinal);
		var query = _api.Single(HttpMethod.Get, "/api/v2/shipments").Query;
		Assert.DoesNotContain("Status=", query, StringComparison.Ordinal);
		Assert.Contains("Page=1", query, StringComparison.Ordinal);
	}

	[Fact]
	public async Task Details_ShowsTheShipmentAndItsScans()
	{
		_api.On(HttpMethod.Get, ShipmentPath, HttpStatusCode.OK, StubApi.Shipment(Tracking));
		_api.On(HttpMethod.Get, ShipmentPath + "/scans", HttpStatusCode.OK, new[]
		{
			new { scanId = "scan::1", trackingNumber = Tracking, scanType = 1, courierId = "COURIER-DEMO-07", location = "Pune hub", scannedAtUtc = DateTimeOffset.Parse("2026-12-01T10:30:00Z"), notes = "Left at gate" }
		});
		var browser = await SignedInAsync("Staff");

		var html = await (await browser.GetAsync($"/shipments/{Tracking}")).Content.ReadAsStringAsync();

		Assert.Contains("DEMO Recipient", html, StringComparison.Ordinal);
		Assert.Contains("data-testid=\"scan-table\"", html, StringComparison.Ordinal);
		Assert.Contains("COURIER-DEMO-07", html, StringComparison.Ordinal);
		Assert.Contains("2026-12-01 10:30", html, StringComparison.Ordinal);
		Assert.Contains("Left at gate", html, StringComparison.Ordinal);
	}

	[Fact]
	public async Task Details_ForAnUnknownShipment_ShowsTheApis404()
	{
		_api.On(HttpMethod.Get, ShipmentPath, _ => StubApi.Problem(HttpStatusCode.NotFound, "Shipment not found.", $"No shipment has tracking number {Tracking}."));
		var browser = await SignedInAsync("Staff");

		var response = await browser.GetAsync($"/shipments/{Tracking}");

		Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
		Assert.Contains($"No shipment has tracking number {Tracking}.", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
	}

	// A malformed tracking number never becomes part of an API request path.
	[Theory]
	[InlineData("not-a-tracking-number")]
	[InlineData("APX-1234")]
	[InlineData("..%2F..%2Fpartner")]
	public async Task Details_ForAMalformedTrackingNumber_IsNotFound_WithoutCallingTheApi(string trackingNumber)
	{
		var browser = await SignedInAsync("Staff");
		var callsBefore = _api.Requests.Count;

		var response = await browser.GetAsync($"/shipments/{trackingNumber}");

		Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
		Assert.Equal(callsBefore, _api.Requests.Count);
	}

	// XSS: data from the API is HTML-encoded, never rendered as markup.
	[Fact]
	public async Task Details_EncodesTheApisData()
	{
		_api.On(HttpMethod.Get, ShipmentPath, HttpStatusCode.OK, StubApi.Shipment(Tracking, name: "<script>alert('x')</script>"));
		_api.On(HttpMethod.Get, ShipmentPath + "/scans", HttpStatusCode.OK, Array.Empty<object>());
		var browser = await SignedInAsync("Staff");

		var html = await (await browser.GetAsync($"/shipments/{Tracking}")).Content.ReadAsStringAsync();

		Assert.DoesNotContain("<script>alert", html, StringComparison.Ordinal);
		Assert.Contains("&lt;script&gt;alert(&#x27;x&#x27;)&lt;/script&gt;", html, StringComparison.Ordinal);
	}

	// XSS: the Not Found page names the tracking number from the address, encoded.
	[Fact]
	public async Task NotFound_EncodesTheTrackingNumberFromTheAddress()
	{
		var browser = await SignedInAsync("Staff");

		var response = await browser.GetAsync("/shipments/%3Cscript%3Ealert(1)%3C%2Fscript%3E");

		Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
		var html = await response.Content.ReadAsStringAsync();
		Assert.DoesNotContain("<script>alert", html, StringComparison.Ordinal);
		Assert.Contains("&lt;script&gt;alert(1)&lt;/script&gt;", html, StringComparison.Ordinal);
	}

	// ---- Roles: read-only staff and administrators ----

	[Fact]
	public async Task ReadOnlyStaff_SeeNoChangeActions()
	{
		_api.On(HttpMethod.Get, ShipmentPath, HttpStatusCode.OK, StubApi.Shipment(Tracking));
		_api.On(HttpMethod.Get, ShipmentPath + "/scans", HttpStatusCode.OK, Array.Empty<object>());
		var staff = await SignedInAsync("Staff");
		var admin = await SignedInAsync("Admin");

		var staffHtml = await (await staff.GetAsync($"/shipments/{Tracking}")).Content.ReadAsStringAsync();
		var adminHtml = await (await admin.GetAsync($"/shipments/{Tracking}")).Content.ReadAsStringAsync();

		Assert.DoesNotContain("data-testid=\"admin-actions\"", staffHtml, StringComparison.Ordinal);
		Assert.DoesNotContain("New shipment", staffHtml, StringComparison.Ordinal);
		Assert.Contains("data-testid=\"admin-actions\"", adminHtml, StringComparison.Ordinal);
		Assert.Contains("data-testid=\"delete-button\"", adminHtml, StringComparison.Ordinal);
	}

	[Theory]
	[InlineData("/shipments/new")]
	[InlineData("/shipments/APX-00000042/edit")]
	public async Task ReadOnlyStaff_OpeningAnAdministratorPage_AreDenied(string path)
	{
		var staff = await SignedInAsync("Staff");
		var callsBefore = _api.Requests.Count;

		var response = await staff.GetAsync(path);

		Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
		Assert.StartsWith("/access-denied", response.PathOf(), StringComparison.Ordinal);
		var denied = await staff.GetAsync(response.PathOf());
		Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
		Assert.Contains("read-only access", await denied.Content.ReadAsStringAsync(), StringComparison.Ordinal);
		Assert.Equal(callsBefore, _api.Requests.Count);
	}

	// ---- Create ----

	private static Dictionary<string, string> NewShipmentForm(string trackingNumber = Tracking) => new()
	{
		["Input.TrackingNumber"] = trackingNumber,
		["Input.RecipientName"] = "DEMO Recipient",
		["Input.RecipientPhone"] = "+919876543210",
		["Input.RecipientAddress"] = "1 Demo Street",
		["Input.RecipientCity"] = "Pune",
		["Input.WeightKg"] = "2.5"
	};

	[Fact]
	public async Task Create_SendsTheFormToTheApi_AndOpensTheNewShipment()
	{
		_api.On(HttpMethod.Post, "/api/v2/shipments", HttpStatusCode.Created, StubApi.Shipment(Tracking));
		var admin = await SignedInAsync("Admin");

		var response = await admin.SubmitAsync("/shipments/new", NewShipmentForm());

		Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
		Assert.Equal($"/shipments/{Tracking}?saved=created", response.PathOf());
		var sent = _api.Single(HttpMethod.Post, "/api/v2/shipments");
		Assert.Equal("Bearer token-for-demo-staff-04", sent.Authorization);
		using var body = JsonDocument.Parse(sent.Body!);
		Assert.Equal(Tracking, body.RootElement.GetProperty("trackingNumber").GetString());
		Assert.Equal("+919876543210", body.RootElement.GetProperty("recipientPhone").GetString());
		Assert.Equal(2.5m, body.RootElement.GetProperty("weightKg").GetDecimal());
	}

	// CSRF (Week 6 security validation): a create posted by a signed-in
	// administrator without the form's antiforgery token is refused before the
	// API is called, so another site cannot create a shipment with the session.
	[Fact]
	public async Task Create_WithoutTheAntiforgeryToken_IsRefused_WithoutCallingTheApi()
	{
		var admin = await SignedInAsync("Admin");
		var page = await admin.GetAsync("/shipments/new");
		var form = Browsing.HiddenFields(await page.Content.ReadAsStringAsync());
		Assert.True(form.Remove("__RequestVerificationToken"));
		foreach (var (name, value) in NewShipmentForm())
			form[name] = value;
		var callsBefore = _api.Requests.Count;

		var response = await admin.PostAsync("/shipments/new", new FormUrlEncodedContent(form));

		Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
		Assert.Equal(callsBefore, _api.Requests.Count);
	}

	[Fact]
	public async Task Create_WithAnInvalidValue_IsCheckedByThePanel_WithoutCallingTheApi()
	{
		var admin = await SignedInAsync("Admin");
		var form = NewShipmentForm("APX-12");
		var callsBefore = _api.Requests.Count;

		var response = await admin.SubmitAsync("/shipments/new", form);

		Assert.Equal(HttpStatusCode.OK, response.StatusCode);
		Assert.Contains("validation-message", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
		Assert.Equal(callsBefore, _api.Requests.Count);
	}

	[Fact]
	public async Task Create_RefusedWithValidationProblemDetails_ShowsEachErrorAtItsField()
	{
		_api.On(HttpMethod.Post, "/api/v2/shipments", _ => StubApi.Validation(
			("RecipientName", "The RecipientName field is required."),
			("$.weightKg", "The JSON value could not be converted.")));
		var admin = await SignedInAsync("Admin");
		var form = NewShipmentForm();
		form["Input.RecipientName"] = string.Empty;

		var response = await admin.SubmitAsync("/shipments/new", form);

		Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
		var html = await response.Content.ReadAsStringAsync();
		Assert.Contains("Please correct the highlighted fields.", html, StringComparison.Ordinal);
		Assert.Contains("<div class=\"validation-message\">The RecipientName field is required.</div>", html, StringComparison.Ordinal);
		Assert.Contains("<div class=\"validation-message\">The JSON value could not be converted.</div>", html, StringComparison.Ordinal);
	}

	[Fact]
	public async Task Create_ForAnExistingTrackingNumber_ShowsTheApis409()
	{
		_api.On(HttpMethod.Post, "/api/v2/shipments", _ => StubApi.Problem(HttpStatusCode.Conflict,
			"The shipment's current state refuses this request.", $"A shipment with tracking number {Tracking} already exists."));
		var admin = await SignedInAsync("Admin");

		var response = await admin.SubmitAsync("/shipments/new", NewShipmentForm());

		Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
		var html = await response.Content.ReadAsStringAsync();
		Assert.Contains($"A shipment with tracking number {Tracking} already exists.", html, StringComparison.Ordinal);
		Assert.Contains($"value=\"{Tracking}\"", html, StringComparison.Ordinal);
	}

	// The API stays the authority: if it refuses the role (403), the panel says so.
	[Fact]
	public async Task Create_RefusedByTheApiWith403_ShowsAPermissionMessage()
	{
		_api.On(HttpMethod.Post, "/api/v2/shipments", _ => StubApi.Problem(HttpStatusCode.Forbidden, "Forbidden"));
		var admin = await SignedInAsync("Admin");

		var response = await admin.SubmitAsync("/shipments/new", NewShipmentForm());

		Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
		Assert.Contains("You do not have permission to do this.", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
	}

	// A server error's detail (exception text in the API's Development mode)
	// is never shown.
	[Fact]
	public async Task Create_WhenTheApiFails_ShowsAGenericMessage_WithoutTheApisDetail()
	{
		_api.On(HttpMethod.Post, "/api/v2/shipments", _ => StubApi.Problem(HttpStatusCode.InternalServerError,
			"An unexpected error occurred.", "System.InvalidOperationException: secret internals at Line 42"));
		var admin = await SignedInAsync("Admin");

		var response = await admin.SubmitAsync("/shipments/new", NewShipmentForm());

		var html = await response.Content.ReadAsStringAsync();
		Assert.Contains("could not complete the request", html, StringComparison.Ordinal);
		Assert.DoesNotContain("secret internals", html, StringComparison.Ordinal);
	}

	// ---- Update ----

	[Fact]
	public async Task Edit_IsFilledFromTheApi_AndSavesWithPut()
	{
		_api.On(HttpMethod.Get, ShipmentPath, HttpStatusCode.OK, StubApi.Shipment(Tracking, city: "Pune"));
		_api.On(HttpMethod.Put, ShipmentPath, HttpStatusCode.OK, StubApi.Shipment(Tracking, city: "Mumbai"));
		var admin = await SignedInAsync("Admin");

		var form = await (await admin.GetAsync($"/shipments/{Tracking}/edit")).Content.ReadAsStringAsync();
		var response = await admin.SubmitAsync($"/shipments/{Tracking}/edit", new Dictionary<string, string>
		{
			["Input.RecipientName"] = "DEMO Recipient",
			["Input.RecipientPhone"] = "+919876543210",
			["Input.RecipientAddress"] = "1 Demo Street",
			["Input.RecipientCity"] = "Mumbai",
			["Input.WeightKg"] = "3"
		});

		Assert.Contains("value=\"Pune\"", form, StringComparison.Ordinal);
		Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
		Assert.Equal($"/shipments/{Tracking}?saved=updated", response.PathOf());
		using var body = JsonDocument.Parse(_api.Single(HttpMethod.Put, ShipmentPath).Body!);
		Assert.Equal("Mumbai", body.RootElement.GetProperty("recipientCity").GetString());
		Assert.Equal(3m, body.RootElement.GetProperty("weightKg").GetDecimal());
	}

	[Fact]
	public async Task Edit_ForAnUnknownShipment_ShowsTheApis404_WithoutAForm()
	{
		_api.On(HttpMethod.Get, ShipmentPath, _ => StubApi.Problem(HttpStatusCode.NotFound, "Shipment not found.", $"No shipment has tracking number {Tracking}."));
		var admin = await SignedInAsync("Admin");

		var response = await admin.GetAsync($"/shipments/{Tracking}/edit");

		Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
		var html = await response.Content.ReadAsStringAsync();
		Assert.Contains($"No shipment has tracking number {Tracking}.", html, StringComparison.Ordinal);
		Assert.DoesNotContain("Save changes", html, StringComparison.Ordinal);
	}

	[Fact]
	public async Task Edit_RefusedWith409_KeepsTheUsersInput()
	{
		_api.On(HttpMethod.Get, ShipmentPath, HttpStatusCode.OK, StubApi.Shipment(Tracking));
		_api.On(HttpMethod.Put, ShipmentPath, _ => StubApi.Problem(HttpStatusCode.Conflict,
			"The shipment's current state refuses this request.", "The shipment was changed by someone else. Please try again."));
		var admin = await SignedInAsync("Admin");

		var response = await admin.SubmitAsync($"/shipments/{Tracking}/edit", new Dictionary<string, string>
		{
			["Input.RecipientName"] = "DEMO Recipient",
			["Input.RecipientPhone"] = "+919876543210",
			["Input.RecipientAddress"] = "1 Demo Street",
			["Input.RecipientCity"] = "Nagpur",
			["Input.WeightKg"] = "3"
		});

		Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
		var html = await response.Content.ReadAsStringAsync();
		Assert.Contains("The shipment was changed by someone else.", html, StringComparison.Ordinal);
		Assert.Contains("value=\"Nagpur\"", html, StringComparison.Ordinal);
	}

	// ---- Browser security headers ----

	[Theory]
	[InlineData("/login")]
	[InlineData("/not-found")]
	public async Task Responses_CarryTheSecurityHeaders(string path)
	{
		var response = await _factory.Browser().GetAsync(path);

		Assert.Equal("nosniff", Assert.Single(response.Headers.GetValues("X-Content-Type-Options")));
		Assert.Equal("DENY", Assert.Single(response.Headers.GetValues("X-Frame-Options")));
		Assert.Equal("no-referrer", Assert.Single(response.Headers.GetValues("Referrer-Policy")));
		var policy = Assert.Single(response.Headers.GetValues("Content-Security-Policy"));
		Assert.Contains("script-src 'self'", policy, StringComparison.Ordinal);
		Assert.Contains("frame-ancestors 'none'", policy, StringComparison.Ordinal);
		// No inline script on the page: the policy would block it.
		Assert.DoesNotContain("<script>", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
	}
}
