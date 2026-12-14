using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace ApexPost.VulnDemo.Controllers;

public sealed record DemoParcel(string TrackingNumber, string City);

// D1, SQL injection: FIXED. Searches the demo table dbo.VulnDemoParcels by city.
[ApiController]
public sealed class ParcelSearchController(IConfiguration configuration) : ControllerBase
{
	[HttpGet("demo/parcels")]
	public async Task<ActionResult<IReadOnlyList<DemoParcel>>> Search(string city, CancellationToken cancellationToken)
	{
		await using var connection = new SqlConnection(configuration.GetConnectionString("VulnDemo"));
		await connection.OpenAsync(cancellationToken);
		await using var command = connection.CreateCommand();

		// Fix for D1: the SQL text is a constant and the city is sent separately as
		// a typed parameter, so SQL Server never parses it as SQL. A payload such
		// as x' OR '1'='1 is only a city name that matches nothing.
		command.CommandText = "SELECT TrackingNumber, City FROM dbo.VulnDemoParcels WHERE City = @city ORDER BY TrackingNumber";
		command.Parameters.Add(new SqlParameter("@city", SqlDbType.NVarChar, 50) { Value = city });

		var parcels = new List<DemoParcel>();
		await using var reader = await command.ExecuteReaderAsync(cancellationToken);
		while (await reader.ReadAsync(cancellationToken))
			parcels.Add(new DemoParcel(reader.GetString(0), reader.GetString(1)));
		return parcels;
	}
}
