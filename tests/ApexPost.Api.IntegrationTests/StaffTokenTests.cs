using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ApexPost.Api.Security;
using ApexPost.Application.Security;
using ApexPost.Domain.Entities;
using ApexPost.Domain.Enums;
using ApexPost.Domain.ValueObjects;
using ApexPost.Infrastructure.Persistence.Sql;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;

namespace ApexPost.Api.IntegrationTests;

// Week 6 Part B: POST /api/v2/auth/token, the admin panel's staff sign-in. The
// staff and their PBKDF2 credentials are written to the disposable database
// through the real stores, and the password check is the Week 2
// StaffAuthenticationService. Each test signs in without a bearer token.
public sealed class StaffTokenTests : IDisposable
{
	private const string SignIn = "/api/v2/auth/token";
	private const string Password = "integration-test-password";
	private const string AdminId = "test-admin-01";
	private const string ClerkId = "test-clerk-01";
	private const string InactiveId = "test-inactive-01";

	private readonly ApiFactory _factory;

	public StaffTokenTests() => _factory = new ApiFactory();

	public void Dispose() => _factory.Dispose();

	[Fact]
	public async Task SignIn_AsAnAdministrator_ReturnsAnAdminToken_ThatCanCreateAShipment()
	{
		await SeedStaffAsync(_factory, (AdminId, StaffRole.Administrator, true));

		var response = await Anonymous(_factory).PostAsJsonAsync(SignIn, new { staffId = AdminId, password = Password });

		Assert.Equal(HttpStatusCode.OK, response.StatusCode);
		var body = await response.Content.ReadFromJsonAsync<JsonElement>();
		Assert.Equal("Bearer", body.GetProperty("tokenType").GetString());
		Assert.Equal(AdminId, body.GetProperty("staffId").GetString());
		Assert.Equal(ApexPostClaims.AdminRole, body.GetProperty("role").GetString());
		Assert.Equal(nameof(StaffRole.Administrator), body.GetProperty("staffRole").GetString());

		var client = Anonymous(_factory).WithToken(body.GetProperty("accessToken").GetString());
		var created = await client.PostAsJsonAsync("/api/v2/shipments", Api.NewShipment("APX-80000001"));
		Assert.Equal(HttpStatusCode.Created, created.StatusCode);
	}

	[Theory]
	[InlineData(StaffRole.CounterClerk)]
	[InlineData(StaffRole.BranchManager)]
	[InlineData(StaffRole.Auditor)]
	public async Task SignIn_AsOtherStaff_ReturnsAReadOnlyStaffToken(StaffRole staffRole)
	{
		await Anonymous(_factory).WithToken(TestTokens.Admin()).CreateAsync("APX-80000002");
		await SeedStaffAsync(_factory, (ClerkId, staffRole, true));

		var token = await SignInAsync(_factory, ClerkId);
		var client = Anonymous(_factory).WithToken(token.GetProperty("accessToken").GetString());

		Assert.Equal(ApexPostClaims.StaffRole, token.GetProperty("role").GetString());
		Assert.Equal(staffRole.ToString(), token.GetProperty("staffRole").GetString());
		Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v2/shipments")).StatusCode);
		Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v2/shipments/APX-80000002")).StatusCode);
		Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v2/shipments/APX-80000002/scans")).StatusCode);
		await (await client.PostAsJsonAsync("/api/v2/shipments", Api.NewShipment("APX-80000003")))
			.AssertProblemAsync(HttpStatusCode.Forbidden);
		await (await client.DeleteAsync("/api/v2/shipments/APX-80000002"))
			.AssertProblemAsync(HttpStatusCode.Forbidden);
	}

	[Fact]
	public async Task SignIn_IssuesTheClaimsAndTheConfiguredLifetime()
	{
		using var factory = new ApiFactory(settings: new Dictionary<string, string?>
		{
			[$"{StaffTokenOptions.ConfigurationSection}:LifetimeMinutes"] = "5"
		});
		await SeedStaffAsync(factory, (AdminId, StaffRole.Administrator, true));
		var before = DateTimeOffset.UtcNow;

		var body = await SignInAsync(factory, AdminId);

		var token = new JsonWebToken(body.GetProperty("accessToken").GetString());
		Assert.Equal(AdminId, token.Subject);
		Assert.Equal(ApexPostClaims.AdminRole, token.GetClaim(ApexPostClaims.Role).Value);
		Assert.Equal("TEST Admin", token.GetClaim(ApexPostClaims.Name).Value);
		Assert.Equal(nameof(StaffRole.Administrator), token.GetClaim(ApexPostClaims.StaffRoleName).Value);
		Assert.False(string.IsNullOrEmpty(token.Id));
		Assert.Equal(TestTokens.Issuer, token.Issuer);
		Assert.InRange(token.ValidTo, before.UtcDateTime.AddMinutes(5).AddSeconds(-1), DateTime.UtcNow.AddMinutes(5).AddSeconds(1));
		Assert.Equal(
			token.ValidTo,
			body.GetProperty("expiresAtUtc").GetDateTimeOffset().UtcDateTime,
			TimeSpan.FromSeconds(1));
	}

	// The same 401 for a wrong password, an unknown staff ID and an inactive
	// account, so the answer does not reveal which accounts exist.
	[Theory]
	[InlineData(AdminId, "wrong-password")]
	[InlineData("no-such-staff", Password)]
	[InlineData(InactiveId, Password)]
	public async Task SignIn_WithBadCredentials_Returns401ProblemDetails_WithoutAToken(string staffId, string password)
	{
		await SeedStaffAsync(_factory, (AdminId, StaffRole.Administrator, true), (InactiveId, StaffRole.Administrator, false));

		var response = await Anonymous(_factory).PostAsJsonAsync(SignIn, new { staffId, password });

		var problem = await response.AssertProblemAsync(HttpStatusCode.Unauthorized);
		Assert.Equal("The staff ID or password is incorrect.", problem.GetProperty("title").GetString());
		var text = await response.Content.ReadAsStringAsync();
		Assert.DoesNotContain("accessToken", text, StringComparison.Ordinal);
		Assert.DoesNotContain(password, text, StringComparison.Ordinal);
	}

	[Theory]
	[InlineData(null, Password, "staffId")]
	[InlineData(AdminId, null, "password")]
	[InlineData("", Password, "staffId")]
	public async Task SignIn_WithAMissingValue_Returns400ValidationProblem(string? staffId, string? password, string field)
	{
		var response = await Anonymous(_factory).PostAsJsonAsync(SignIn, new { staffId, password });

		await response.AssertValidationErrorAsync(field);
	}

	[Fact]
	public async Task SignIn_AboveTheRateLimit_Returns429ProblemDetails()
	{
		using var factory = new ApiFactory(settings: new Dictionary<string, string?>
		{
			[$"{StaffTokenOptions.ConfigurationSection}:PermitLimit"] = "2",
			[$"{StaffTokenOptions.ConfigurationSection}:WindowSeconds"] = "3600"
		});
		var client = Anonymous(factory);
		var attempt = new { staffId = "no-such-staff", password = "wrong-password" };

		await (await client.PostAsJsonAsync(SignIn, attempt)).AssertProblemAsync(HttpStatusCode.Unauthorized);
		await (await client.PostAsJsonAsync(SignIn, attempt)).AssertProblemAsync(HttpStatusCode.Unauthorized);
		var refused = await client.PostAsJsonAsync(SignIn, attempt);
		var problem = await refused.AssertProblemAsync(HttpStatusCode.TooManyRequests);
		Assert.Equal("Too many sign-in attempts. Please try again later.", problem.GetProperty("title").GetString());
		Assert.True(refused.Headers.RetryAfter is not null);
	}

	// Unlike /dev/token, the staff sign-in is part of the API in every environment.
	[Fact]
	public async Task SignIn_WorksOutsideDevelopment()
	{
		using var factory = new ApiFactory("Production");
		await SeedStaffAsync(factory, (AdminId, StaffRole.Administrator, true));

		var body = await SignInAsync(factory, AdminId);

		Assert.Equal(ApexPostClaims.AdminRole, body.GetProperty("role").GetString());
	}

	[Fact]
	public async Task SignIn_InVersion1_DoesNotExist()
	{
		var response = await _factory.CreateClient().PostAsJsonAsync(
			"/api/v1/auth/token", new { staffId = AdminId, password = Password });

		await response.AssertProblemAsync(HttpStatusCode.NotFound);
	}

	private static HttpClient Anonymous(ApiFactory factory) => factory.CreateClient().WithToken(null);

	private static async Task<JsonElement> SignInAsync(ApiFactory factory, string staffId)
	{
		var response = await Anonymous(factory).PostAsJsonAsync(SignIn, new { staffId, password = Password });
		Assert.Equal(HttpStatusCode.OK, response.StatusCode);
		return await response.Content.ReadFromJsonAsync<JsonElement>();
	}

	// One fictional branch, the given staff and a credential for each, written
	// through the real DbContext and credential store.
	private static async Task SeedStaffAsync(ApiFactory factory, params (string Id, StaffRole Role, bool Active)[] people)
	{
		using var scope = factory.Services.CreateScope();
		var database = scope.ServiceProvider.GetRequiredService<ApexPostDbContext>();
		var branch = new BranchCode("TS01");
		database.Branches.Add(new Branch(
			branch, "TEST Branch", "TEST Region", "Test hours only", [new CounterTerminal("TEST-T01-01", "TEST Counter 1")]));
		foreach (var (id, role, active) in people)
		{
			var staff = new Staff(id, role == StaffRole.Administrator ? "TEST Admin" : "TEST Staff", $"{id}@example.invalid", role, branch);
			if (!active)
				staff.Deactivate();
			database.Staff.Add(staff);
		}
		await database.SaveChangesAsync();

		var credentials = await Task.WhenAll(people.Select(person =>
			Task.Run(() => StaffPasswordHasher.CreateCredential(person.Id, Password))));
		await scope.ServiceProvider.GetRequiredService<IStaffCredentialProvisioning>().AddMissingAsync(credentials);
	}
}
