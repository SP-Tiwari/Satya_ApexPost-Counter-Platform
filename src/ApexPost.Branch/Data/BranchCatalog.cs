using System.Text.Json;

namespace ApexPost.Branch.Data;

// An ApexPost branch (UC6). The branches are fictional, made up for this
// assignment.
public sealed record BranchOffice(
	string Id,
	string Name,
	string City,
	string Address,
	string Phone,
	string OpeningHours,
	double Latitude,
	double Longitude)
{
	public Location Location => new(Latitude, Longitude);
}

// The branch list, read from the app package's Resources/Raw/branches.json
// (the API has no branch endpoint; see the API gaps in WEEK9-DESIGN.md).
// Read once and kept for the life of the app.
public static class BranchCatalog
{
	private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
	private static IReadOnlyList<BranchOffice>? branches;

	public static async Task<IReadOnlyList<BranchOffice>> GetAllAsync()
	{
		if (branches is not null)
			return branches;

		await using var file = await FileSystem.OpenAppPackageFileAsync("branches.json");
		branches = await JsonSerializer.DeserializeAsync<List<BranchOffice>>(file, JsonOptions) ?? [];
		return branches;
	}

	public static async Task<BranchOffice?> FindAsync(string id) =>
		(await GetAllAsync()).FirstOrDefault(branch => branch.Id == id);
}
