using System.Text.Json;
using System.Text.Json.Serialization;

namespace ApexPost.Branch.Data;

// The counter intake records (UC2), kept on the device as one JSON file in
// the app's data folder (FileSystem.AppDataDirectory), with the photos in a
// folder next to it. A JSON file, not a database: the allowed packages for
// this week include none, and a branch records a few dozen intakes a day.
// Registered once (singleton), so every screen reads the same records.
public sealed class IntakeStore
{
	private static readonly JsonSerializerOptions JsonOptions = new()
	{
		WriteIndented = true,
		Converters = { new JsonStringEnumConverter() }
	};

	private readonly SemaphoreSlim gate = new(1, 1);
	private readonly string filePath = Path.Combine(FileSystem.AppDataDirectory, "intake-records.json");

	// Where intake photos are kept.
	public static string PhotoFolder { get; } = Path.Combine(FileSystem.AppDataDirectory, "intake-photos");

	public async Task<IReadOnlyList<IntakeRecord>> GetAllAsync()
	{
		await gate.WaitAsync();
		try
		{
			return await ReadAsync();
		}
		finally
		{
			gate.Release();
		}
	}

	// The most recent intake of a shipment, for its details page.
	public async Task<IntakeRecord?> GetLatestAsync(string trackingNumber) =>
		(await GetAllAsync())
			.Where(record => record.TrackingNumber == trackingNumber)
			.MaxBy(record => record.ReceivedAt);

	public async Task AddAsync(IntakeRecord record)
	{
		await gate.WaitAsync();
		try
		{
			var records = (await ReadAsync()).ToList();
			records.Add(record);
			await using var file = File.Create(filePath);
			await JsonSerializer.SerializeAsync(file, records, JsonOptions);
		}
		finally
		{
			gate.Release();
		}
	}

	private async Task<IReadOnlyList<IntakeRecord>> ReadAsync()
	{
		if (!File.Exists(filePath))
			return [];

		await using var file = File.OpenRead(filePath);
		return await JsonSerializer.DeserializeAsync<List<IntakeRecord>>(file, JsonOptions) ?? [];
	}
}
