using System.Net.Http.Json;
using ApexPost.VulnDemo.Controllers;
using Microsoft.Data.SqlClient;

namespace ApexPost.VulnDemo.Tests;

// D1, SQL injection: the city search on a disposable SQL Server database with
// three fictional parcels in its own demo table.
public sealed class D1SqlInjectionTests : IClassFixture<D1SqlInjectionTests.DemoDatabase>
{
	private const string Injection = "x' OR '1'='1";

	private readonly DemoDatabase _database;

	public D1SqlInjectionTests(DemoDatabase database) => _database = database;

	[Fact]
	public async Task Search_KnownCity_ReturnsOnlyThatCitysParcels()
	{
		var parcels = await SearchAsync("Pune");

		Assert.Equal("APX-DEMO-0002", Assert.Single(parcels).TrackingNumber);
	}

	[Fact]
	public async Task Search_InjectionPayload_IsTreatedAsACityName_AndReturnsNothing()
	{
		var parcels = await SearchAsync(Injection);

		Assert.Empty(parcels);
	}

	private async Task<IReadOnlyList<DemoParcel>> SearchAsync(string city)
	{
		await using var factory = new VulnDemoFactory(new Dictionary<string, string?>
		{
			["ConnectionStrings:VulnDemo"] = _database.ConnectionString
		});
		var response = await factory.CreateClient().GetAsync($"/demo/parcels?city={Uri.EscapeDataString(city)}");
		response.EnsureSuccessStatusCode();
		return (await response.Content.ReadFromJsonAsync<List<DemoParcel>>())!;
	}

	public sealed class DemoDatabase : IDisposable
	{
		private const string CreateTable =
			"""
			CREATE TABLE dbo.VulnDemoParcels
			(
				TrackingNumber varchar(20) NOT NULL PRIMARY KEY,
				City nvarchar(50) NOT NULL
			);
			INSERT INTO dbo.VulnDemoParcels (TrackingNumber, City)
			VALUES ('APX-DEMO-0001', N'Mumbai'), ('APX-DEMO-0002', N'Pune'), ('APX-DEMO-0003', N'Kolkata');
			""";

		private readonly DisposableSqlDatabase _database = DisposableSqlDatabase.Create();

		public DemoDatabase()
		{
			using var connection = new SqlConnection(_database.ConnectionString);
			connection.Open();
			using var command = new SqlCommand(CreateTable, connection);
			command.ExecuteNonQuery();
		}

		public string ConnectionString => _database.ConnectionString;

		public void Dispose() => _database.Dispose();
	}
}
