using System.Net;
using System.Reflection;
using System.Security.Claims;
using ApexPost.Admin.ApiErrors;
using ApexPost.Admin.Authentication;
using ApexPost.Admin.Shipments;
using ApexPost.Client;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace ApexPost.Admin.Tests;

// The panel's own rules, tested directly: how API failures are shown, where
// a sign-in may return to, when a session's token has expired, the delete
// outcomes and the API address check.
public sealed class ApiProblemTests
{
	private static readonly Dictionary<string, IEnumerable<string>> NoHeaders = [];

	[Fact]
	public void ValidationProblem_KeepsEachFieldsMessages()
	{
		var exception = new ApiException<ValidationProblemDetails>("400", 400, null, NoHeaders, new ValidationProblemDetails
		{
			Errors = new Dictionary<string, ICollection<string>> { ["RecipientPhone"] = ["Use E.164."] }
		}, null);

		var problem = ApiProblem.From(exception)!;

		Assert.Equal(400, problem.Status);
		Assert.Equal(["Use E.164."], problem.FieldErrors["recipientphone"]);
	}

	[Theory]
	[InlineData(401, "Your session has expired. Please sign in again.")]
	[InlineData(403, "You do not have permission to do this. Only administrators can create, edit or delete shipments.")]
	[InlineData(404, "The detail.")]
	[InlineData(409, "The detail.")]
	[InlineData(429, "The title.")]
	[InlineData(415, "The title. The detail.")]
	[InlineData(500, "The ApexPost API could not complete the request. Please try again later.")]
	public void ProblemDetails_IsShownAsTheMessageForItsStatus(int status, string message)
	{
		var exception = new ApiException<ProblemDetails>("error", status, null, NoHeaders,
			new ProblemDetails { Title = "The title.", Detail = "The detail." }, null);

		var problem = ApiProblem.From(exception)!;

		Assert.Equal(status, problem.Status);
		Assert.Equal(message, problem.Message);
		Assert.Equal(status == 401, problem.IsUnauthorized);
		Assert.Equal(status == 404, problem.IsNotFound);
	}

	[Fact]
	public void ApiExceptionWithoutABody_UsesTheStatusDefault()
	{
		var problem = ApiProblem.From(new ApiException("409", 409, null, NoHeaders, null))!;

		Assert.Equal("The change conflicts with the shipment's current state. Reload it and try again.", problem.Message);
	}

	[Fact]
	public void NetworkFailureOrTimeout_IsServiceUnavailable()
	{
		Assert.Equal(503, ApiProblem.From(new HttpRequestException("refused"))!.Status);
		Assert.Equal(503, ApiProblem.From(new TaskCanceledException("timeout"))!.Status);
	}

	[Fact]
	public void AnyOtherException_IsNotAnApiProblem() =>
		Assert.Null(ApiProblem.From(new InvalidOperationException("bug")));
}

public sealed class StaffPrincipalTests
{
	private static readonly DateTimeOffset Now = new(2026, 12, 13, 12, 0, 0, TimeSpan.Zero);

	private static ClaimsPrincipal SignedIn(DateTimeOffset expires) =>
		StaffPrincipal.Create(new StaffTokenResponse
		{
			AccessToken = "the-token",
			TokenType = "Bearer",
			ExpiresAtUtc = expires,
			StaffId = "demo-staff-04",
			Name = "DEMO Staff 04",
			Role = StaffPrincipal.AdminRole,
			StaffRole = "Administrator"
		});

	[Fact]
	public void Create_HoldsTheIdentityAndTheToken()
	{
		var user = SignedIn(Now.AddHours(1));

		Assert.Equal("DEMO Staff 04", user.Identity!.Name);
		Assert.True(user.IsInRole(StaffPrincipal.AdminRole));
		Assert.Equal("the-token", user.AccessToken());
		Assert.False(user.HasExpiredToken(Now));
	}

	[Fact]
	public void HasExpiredToken_AtOrAfterTheExpiry_OrWithoutOne()
	{
		Assert.True(SignedIn(Now).HasExpiredToken(Now));
		Assert.True(SignedIn(Now.AddMinutes(-1)).HasExpiredToken(Now));
		Assert.True(new ClaimsPrincipal(new ClaimsIdentity("Cookies")).HasExpiredToken(Now));
	}

	[Fact]
	public void AccessToken_OfAnAnonymousUser_IsNull() =>
		Assert.Null(new ClaimsPrincipal(new ClaimsIdentity()).AccessToken());

	[Theory]
	[InlineData("/shipments?status=Created", "/shipments?status=Created")]
	[InlineData("/", "/")]
	[InlineData(null, "/")]
	[InlineData("", "/")]
	[InlineData("shipments", "/")]
	[InlineData("https://attacker.example/", "/")]
	[InlineData("//attacker.example/", "/")]
	[InlineData("/\\attacker.example/", "/")]
	[InlineData("/redirect?to=https://attacker.example/", "/")]
	public void SafeReturnUrl_AllowsOnlyAPathOnThisSite(string? returnUrl, string expected) =>
		Assert.Equal(expected, StaffSession.SafeReturnUrl(returnUrl));

	[Fact]
	public async Task CircuitRevalidation_EndsTheStateOnceTheTokenHasExpired()
	{
		var clock = new TestClock(Now);
		using var provider = new TokenExpiryAuthenticationStateProvider(clock, NullLoggerFactory.Instance);
		var validate = typeof(TokenExpiryAuthenticationStateProvider).GetMethod(
			"ValidateAuthenticationStateAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;
		var state = new AuthenticationState(SignedIn(Now.AddMinutes(30)));

		var before = await (Task<bool>)validate.Invoke(provider, [state, CancellationToken.None])!;
		clock.Advance(TimeSpan.FromMinutes(31));
		var after = await (Task<bool>)validate.Invoke(provider, [state, CancellationToken.None])!;

		Assert.True(before);
		Assert.False(after);
	}
}

public sealed class ShipmentDeletionTests
{
	private const string Tracking = "APX-00000042";

	private static ShipmentDeletion Deletion(StubApi api) =>
		new(new ApexPostApiClient(new HttpClient(api) { BaseAddress = new Uri(StubApi.BaseUrl) }));

	[Fact]
	public async Task Delete_AcceptedByTheApi_IsDeleted()
	{
		var api = new StubApi().On(HttpMethod.Delete, $"/api/v2/shipments/{Tracking}", HttpStatusCode.NoContent);

		var result = await Deletion(api).DeleteAsync(Tracking);

		Assert.Equal(ShipmentDeletionOutcome.Deleted, result.Outcome);
		api.Single(HttpMethod.Delete, $"/api/v2/shipments/{Tracking}");
	}

	[Fact]
	public async Task Delete_AfterTheShipmentLeftCreated_ShowsTheApis409()
	{
		var api = new StubApi().On(HttpMethod.Delete, $"/api/v2/shipments/{Tracking}", _ => StubApi.Problem(HttpStatusCode.Conflict,
			"The shipment's current state refuses this request.", "Only a shipment in Created status can be deleted."));

		var result = await Deletion(api).DeleteAsync(Tracking);

		Assert.Equal(ShipmentDeletionOutcome.Failed, result.Outcome);
		Assert.Equal(409, result.Problem!.Status);
		Assert.Equal("Only a shipment in Created status can be deleted.", result.Problem.Message);
	}

	[Fact]
	public async Task Delete_WithARefusedToken_EndsTheSession()
	{
		var api = new StubApi().On(HttpMethod.Delete, $"/api/v2/shipments/{Tracking}", _ => StubApi.Problem(HttpStatusCode.Unauthorized, "Unauthorized"));

		var result = await Deletion(api).DeleteAsync(Tracking);

		Assert.Equal(ShipmentDeletionOutcome.SessionExpired, result.Outcome);
	}

	[Fact]
	public async Task Delete_OfAMalformedTrackingNumber_NeverCallsTheApi()
	{
		var api = new StubApi();

		var result = await Deletion(api).DeleteAsync("../partner");

		Assert.Equal(404, result.Problem!.Status);
		Assert.Empty(api.Requests);
	}
}

public sealed class ApexPostApiRegistrationTests
{
	// The panel sends access tokens to the API, so only an https address is accepted.
	[Theory]
	[InlineData(null)]
	[InlineData("not a url")]
	[InlineData("http://localhost:5280/")]
	public void AddApexPostApi_WithoutAnHttpsAddress_Fails(string? baseUrl)
	{
		var configuration = new ConfigurationBuilder()
			.AddInMemoryCollection(new Dictionary<string, string?> { [ApexPostApiRegistration.BaseUrlKey] = baseUrl })
			.Build();

		Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddApexPostApi(configuration));
	}
}
