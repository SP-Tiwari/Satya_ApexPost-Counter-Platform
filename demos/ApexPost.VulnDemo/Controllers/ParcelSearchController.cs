using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace ApexPost.VulnDemo.Controllers;

public sealed record DemoParcel(string TrackingNumber, string City);

// D1, SQL injection. Searches the demo table dbo.VulnDemoParcels by city.
[ApiController]
public sealed class ParcelSearchController(IConfiguration configuration) : ControllerBase
{
	[HttpGet("demo/parcels")]
	public async Task<ActionResult<IReadOnlyList<DemoParcel>>> Search(string city, CancellationToken cancellationToken)
	{
		await using var connection = new SqlConnection(configuration.GetConnectionString("VulnDemo"));
		await connection.OpenAsync(cancellationToken);
		await using var command = connection.CreateCommand();

		// DELIBERATELY VULNERABLE (D1, SQL injection): the city from the query
		// string is concatenated into the SQL text, so x' OR '1'='1 returns every row.
		command.CommandText = "SELECT TrackingNumber, City FROM dbo.VulnDemoParcels WHERE City = '" + city + "' ORDER BY TrackingNumber";

		var parcels = new List<DemoParcel>();
		await using var reader = await command.ExecuteReaderAsync(cancellationToken);
		while (await reader.ReadAsync(cancellationToken))
			parcels.Add(new DemoParcel(reader.GetString(0), reader.GetString(1)));
		return parcels;
	}
}
