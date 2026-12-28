using System.Collections.ObjectModel;
using ApexPost.Branch.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

// One branch in the finder's list, with its distance from the reference point.
public sealed record BranchDistance(BranchOffice Office, double Kilometres);

// The nearest branch finder (UC6), opened by route (branch-finder) from the
// dashboard. The branches come from Resources/Raw/branches.json and are
// sorted by their distance (Location.CalculateDistance) from a reference
// point: the phone's location on Android, or a city staff choose (Windows,
// decision D8; also on Android when location is refused or no fix comes).
public sealed partial class BranchFinderViewModel : ViewModelBase
{
	private IReadOnlyList<BranchOffice> branches = [];

	public BranchFinderViewModel()
	{
		StatusText = string.Empty;
		IsAndroid = DeviceInfo.Platform == DevicePlatform.Android;
		ShowCityChoice = !IsAndroid;
	}

	public bool IsAndroid { get; }

	public ObservableCollection<BranchDistance> Items { get; } = [];

	public ObservableCollection<string> Cities { get; } = [];

	// The city picker: always on Windows; on Android after a refusal or no fix.
	[ObservableProperty]
	public partial bool ShowCityChoice { get; private set; }

	// Two-way bound to the city picker.
	[ObservableProperty]
	public partial string? SelectedCity { get; set; }

	[ObservableProperty]
	public partial string StatusText { get; private set; }

	[ObservableProperty]
	public partial string? PermissionMessage { get; private set; }

	// Run when the page appears: read the branches, then sort them from the
	// phone's location (Android) or wait for a city (Windows). Back from a
	// branch's details the list is kept as it was (no new location fix).
	[RelayCommand]
	private async Task LoadAsync()
	{
		if (Items.Count > 0)
			return;

		if (!await RunAsync(async () => branches = await BranchCatalog.GetAllAsync()))
			return;

		if (Cities.Count == 0)
			foreach (var city in branches.Select(b => b.City).Distinct().Order(StringComparer.OrdinalIgnoreCase))
				Cities.Add(city);

		if (!IsAndroid)
		{
			StatusText = "Location is not available on this device. Choose your city to sort the branches by distance.";
			Show(branches.Select(b => new BranchDistance(b, double.NaN)).OrderBy(d => d.Office.City).ThenBy(d => d.Office.Name));
			return;
		}

		await LocateAsync();
	}

	// Android: ask for location now (the moment it is needed), take one fix
	// and sort the branches from it.
	[RelayCommand]
	private async Task LocateAsync()
	{
		PermissionMessage = null;
		var outcome = await DevicePermissions.RequestAsync<Permissions.LocationWhenInUse>();
		if (outcome != PermissionOutcome.Granted)
		{
			PermissionMessage = outcome == PermissionOutcome.Denied
				? "Location access was refused. Allow it to find the nearest branch, or choose your city."
				: "Location access is turned off for ApexPost Branch. Open settings to allow it, or choose your city.";
			ShowCityChoice = true;
			return;
		}

		StatusText = $"Getting your location (up to {LocationFix.Timeout.TotalSeconds:0} seconds)…";
		Location? fix = null;
		await RunAsync(async () => fix = await LocationFix.GetAsync());
		if (fix is null)
		{
			StatusText = $"{LocationFix.NoFixMessage} Try again, or choose your city.";
			ShowCityChoice = true;
			return;
		}

		SortFrom(fix);
		StatusText = $"Nearest to your location (±{fix.Accuracy:F0} m).";
	}

	[RelayCommand]
	private static void OpenSettings() => DevicePermissions.OpenSettings();

	// The reference point for a chosen city: the centre of its branches.
	partial void OnSelectedCityChanged(string? value)
	{
		var cityBranches = branches.Where(b => string.Equals(b.City, value, StringComparison.OrdinalIgnoreCase)).ToArray();
		if (cityBranches.Length == 0)
			return;

		SortFrom(new Location(cityBranches.Average(b => b.Latitude), cityBranches.Average(b => b.Longitude)));
		StatusText = $"Sorted by distance from {value}.";
	}

	// Only the branch's ID is passed; the details page reads the branch from
	// the catalog again (decision D6).
	[RelayCommand]
	private static Task OpenBranchAsync(BranchDistance? item) =>
		item is null ? Task.CompletedTask : Shell.Current.GoToAsync(Routes.BranchDetailsFor(item.Office.Id));

	private void SortFrom(Location from) =>
		Show(branches
			.Select(b => new BranchDistance(b, Location.CalculateDistance(from, b.Location, DistanceUnits.Kilometers)))
			.OrderBy(d => d.Kilometres));

	private void Show(IEnumerable<BranchDistance> items)
	{
		Items.Clear();
		foreach (var item in items)
			Items.Add(item);
	}
}
