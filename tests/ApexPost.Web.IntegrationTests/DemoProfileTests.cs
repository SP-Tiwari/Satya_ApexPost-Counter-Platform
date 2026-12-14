using System.Text.Json;
using System.Text.RegularExpressions;
using ApexPost.Domain.Entities;
using ApexPost.Domain.Enums;
using ApexPost.Infrastructure.Persistence.Sql;
using Microsoft.EntityFrameworkCore;

namespace ApexPost.Web.IntegrationTests;

// The documented demo starts the "demo" launch profile. These tests read that
// profile's real settings, so a sale keeps working on the seed alone.
public sealed partial class DemoProfileTests
{
	private const string Password = "fictional-demo-test-password";

	[GeneratedRegex("Password|ApiKey|ConnectionStrings|Secret", RegexOptions.IgnoreCase)]
	private static partial Regex SecretSettingName();
	private const string Clerk = "demo-staff-01";
	private const string Auditor = "demo-staff-03";

	[Fact]
	public async Task DemoProfile_ClerkCompletesASaleOnTheSeedAlone()
	{
		await using var factory = CreateDemoFactory();
		using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
		{
			BaseAddress = new Uri("https://localhost"),
			AllowAutoRedirect = false
		});
		await SignInAsync(client);

		var page = await client.GetStringAsync("/Transactions/Create");
		var transactionId = HtmlPatterns.TransactionId().Match(page).Groups[1].Value;
		Assert.False(string.IsNullOrEmpty(transactionId));
		Assert.Contains("value=\"DEMO Cash\"", page, StringComparison.Ordinal);

		using var form = new FormUrlEncodedContent(
		[
			new("TransactionId", transactionId),
			new("CounterTerminalId", "DEMO-T01-01"),
			new("PaymentMethod", "DEMO Cash"),
			new("GoodsSku", "DEMO-SKU-002"),
			new("GoodsQuantity", "1"),
			new("IncludeShipping", "false"),
			new("__RequestVerificationToken", Token(page))
		]);
		var response = await client.PostAsync("/Transactions/Create", form);

		Assert.Equal(System.Net.HttpStatusCode.Redirect, response.StatusCode);
		await using var context = TestSqlServer.Database.CreateContext();
		var id = Guid.Parse(transactionId);
		Assert.Equal(
			"Paid",
			await context.Database
				.SqlQuery<string>($"SELECT Status AS Value FROM dbo.CounterTransactions WHERE TransactionId = {id}")
				.SingleAsync());
	}

	[Fact]
	public async Task DemoProfile_AuditorSeesTheSeededShipmentsAndMoneyOrders()
	{
		await using var factory = CreateDemoFactory();
		using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
		{
			BaseAddress = new Uri("https://localhost"),
			AllowAutoRedirect = false
		});
		await SignInAsync(client, Auditor);

		var shipping = await client.GetStringAsync("/Reports/ShippingVolume");
		var moneyOrders = await client.GetStringAsync("/Reports/BranchAuditor");

		Assert.Contains("DEMO-ZONE-01", shipping, StringComparison.Ordinal);
		Assert.Contains("Express", shipping, StringComparison.Ordinal);
		Assert.Contains("Registered", shipping, StringComparison.Ordinal);
		foreach (var branch in new[] { "DM01", "DM02", "DM03", "DM04", "DM05" })
			Assert.Contains(branch, moneyOrders, StringComparison.Ordinal);
	}

	[Fact]
	public async Task DemoProfile_SeedsTheDemoTrackedShipmentsOnce()
	{
		await using var factory = CreateDemoFactory();
		_ = factory.Server;

		await using var context = TestSqlServer.Database.CreateContext();
		var counts = await context.Set<TrackedShipment>()
			.GroupBy(shipment => shipment.Status)
			.Select(group => new { group.Key, Count = group.Count() })
			.ToDictionaryAsync(group => group.Key, group => group.Count);
		Assert.Equal(5, counts[ShipmentStatus.Created]);
		Assert.Equal(3, counts[ShipmentStatus.PickedUp]);
		Assert.Equal(5, counts[ShipmentStatus.InTransit]);
		Assert.Equal(7, counts[ShipmentStatus.OutForDelivery]);
		Assert.Equal(6, counts[ShipmentStatus.Delivered]);
		Assert.False(counts.ContainsKey(ShipmentStatus.Failed));

		// The startup seed already ran, so a further run on this database adds nothing.
		await using var scope = factory.Services.CreateAsyncScope();
		Assert.Equal(0, await scope.ServiceProvider
			.GetRequiredService<SqlDemoTrackedShipmentSeeder>()
			.InitializeAsync());
		Assert.Equal(26, await context.Set<TrackedShipment>().CountAsync());
	}

	[Fact]
	public async Task WithoutTheDemoProfile_NoTrackedShipmentsAreSeeded()
	{
		await using var factory = new ApexPostWebApplicationFactory();
		_ = factory.Server;

		await using var context = TestSqlServer.Database.CreateContext();
		Assert.False(await context.Set<TrackedShipment>().AnyAsync());
	}

	[Fact]
	public void DemoProfile_RunsInDevelopmentAndHoldsNoSecrets()
	{
		var settings = DemoSettings();

		Assert.Equal("Development", settings["ASPNETCORE_ENVIRONMENT"]);
		Assert.DoesNotContain(
			settings.Keys,
			key => SecretSettingName().IsMatch(key));
	}

	[Theory]
	[InlineData("Transactions__TaxRates__ZeroRated", "0")]
	[InlineData("Transactions__PaymentMethods__0", "DEMO Cash")]
	public void DemoSaleSettings_ExistOnlyInTheDemoProfile(string key, string value)
	{
		Assert.Equal(value, DemoSettings()[key]);

		using var profiles = ReadProfiles();
		foreach (var profile in profiles.RootElement.GetProperty("profiles").EnumerateObject()
			.Where(profile => profile.Name != "demo"))
		{
			Assert.False(
				profile.Value.GetProperty("environmentVariables").TryGetProperty(key, out _),
				$"{key} is in the {profile.Name} profile.");
		}

		Assert.DoesNotContain(
			"\"Transactions\"",
			File.ReadAllText(Path.Combine(RepositoryRoot(), "src", "ApexPost.Web", "appsettings.json")),
			StringComparison.Ordinal);
	}

	private static async Task SignInAsync(HttpClient client, string staffId = Clerk)
	{
		var page = await client.GetStringAsync("/Account/SignIn");
		using var form = new FormUrlEncodedContent(
		[
			new("StaffId", staffId),
			new("Password", Password),
			new("__RequestVerificationToken", Token(page))
		]);

		var response = await client.PostAsync("/Account/SignIn", form);

		Assert.Equal(System.Net.HttpStatusCode.Redirect, response.StatusCode);
	}

	private static string Token(string html)
	{
		var token = HtmlPatterns.AntiforgeryToken().Match(html).Groups[1].Value;
		Assert.False(string.IsNullOrEmpty(token));
		return token;
	}

	private static WebApplicationFactory<Program> CreateDemoFactory()
	{
		var settings = DemoSettings();
		return new ApexPostWebApplicationFactory().WithWebHostBuilder(builder =>
		{
			foreach (var (key, value) in settings)
				builder.UseSetting(key.Replace("__", ":", StringComparison.Ordinal), value);
			builder.UseSetting("DemoData:StaffPassword", Password);
		});
	}

	private static Dictionary<string, string> DemoSettings()
	{
		using var profiles = ReadProfiles();
		return profiles.RootElement
			.GetProperty("profiles")
			.GetProperty("demo")
			.GetProperty("environmentVariables")
			.EnumerateObject()
			.ToDictionary(setting => setting.Name, setting => setting.Value.GetString()!);
	}

	private static JsonDocument ReadProfiles() =>
		JsonDocument.Parse(File.ReadAllText(Path.Combine(
			RepositoryRoot(), "src", "ApexPost.Web", "Properties", "launchSettings.json")));

	private static string RepositoryRoot()
	{
		var directory = new DirectoryInfo(AppContext.BaseDirectory);
		while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "ApexPost.slnx")))
			directory = directory.Parent;
		return directory?.FullName
			?? throw new InvalidOperationException("The repository root was not found.");
	}
}
