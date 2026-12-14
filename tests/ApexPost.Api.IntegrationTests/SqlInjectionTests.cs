using System.Net.Http.Json;
using ApexPost.Api.Models;

namespace ApexPost.Api.IntegrationTests;

// Week 6 security validation, SQL injection: the free-text city filter of the
// shipment list (GET /api/v2/shipments?city=) reaches SQL Server only as a query
// parameter (a LINQ comparison in SqlTrackedShipmentRepository.GetPageAsync).
// Classic payloads are therefore a city name that matches nothing; they neither
// widen the result nor change data. Runs on the disposable test database.
public sealed class SqlInjectionTests : IDisposable
{
	private readonly ApiFactory _factory = new();
	private readonly HttpClient _client;

	public SqlInjectionTests() => _client = _factory.CreateClient();

	public void Dispose() => _factory.Dispose();

	[Theory]
	[InlineData("x' OR '1'='1")]
	[InlineData("x' OR 1=1 --")]
	[InlineData("Pune' --")]
	[InlineData("Pune'; DELETE FROM TrackedShipments; --")]
	public async Task List_CityFilterWithInjectionPayload_MatchesNothing_AndChangesNothing(string payload)
	{
		await _client.CreateAsync("APX-30000101", city: "Pune");
		await _client.CreateAsync("APX-30000102", city: "Mumbai");

		var filtered = await _client.GetFromJsonAsync<ShipmentPageResponse>(
			$"{Api.Shipments}?city={Uri.EscapeDataString(payload)}");

		Assert.Empty(filtered!.Items);
		Assert.Equal(0, filtered.TotalCount);
		var all = await _client.GetFromJsonAsync<ShipmentPageResponse>(Api.Shipments);
		Assert.Equal(2, all!.TotalCount);
	}

	// The control: the same filter still finds a real city.
	[Fact]
	public async Task List_CityFilter_StillMatchesARealCity()
	{
		await _client.CreateAsync("APX-30000101", city: "Pune");
		await _client.CreateAsync("APX-30000102", city: "Mumbai");

		var filtered = await _client.GetFromJsonAsync<ShipmentPageResponse>($"{Api.Shipments}?city=Pune");

		Assert.Equal("APX-30000101", Assert.Single(filtered!.Items).TrackingNumber);
	}
}
