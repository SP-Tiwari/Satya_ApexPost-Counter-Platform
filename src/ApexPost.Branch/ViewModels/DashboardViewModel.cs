using System.Globalization;
using ApexPost.Branch.Data;
using ApexPost.Branch.Mvvm;
using ApexPost.Client;

namespace ApexPost.Branch.ViewModels;

// Dashboard screen: the four statistic cards and the quick actions.
public sealed class DashboardViewModel : ViewModelBase
{
	private const string NotLoaded = "–";

	private readonly IShipmentDataService dataService;
	private string allCount = NotLoaded;
	private string inTransitCount = NotLoaded;
	private string deliveredCount = NotLoaded;
	private string failedCount = NotLoaded;

	public DashboardViewModel(IShipmentDataService dataService, StaffTokenResponse staff)
	{
		this.dataService = dataService;
		Greeting = $"Hello, {staff.Name}";
		RoleText = staff.Role == "Admin"
			? $"{staff.StaffId} · Administrator: can create, edit and delete shipments"
			: $"{staff.StaffId} · Read-only: can view shipments";

		LoadCommand = new AsyncRelayCommand(LoadAsync);
		// Quick actions go to the flyout routes with absolute Shell routes.
		GoToShipmentsCommand = new AsyncRelayCommand(() => Shell.Current.GoToAsync("//shipments"));
		GoToNewShipmentCommand = new AsyncRelayCommand(() => Shell.Current.GoToAsync("//newshipment"));
		GoToSettingsCommand = new AsyncRelayCommand(() => Shell.Current.GoToAsync("//settings"));
	}

	public string Greeting { get; }

	public string RoleText { get; }

	public string AllCount { get => allCount; private set => SetProperty(ref allCount, value); }

	public string InTransitCount { get => inTransitCount; private set => SetProperty(ref inTransitCount, value); }

	public string DeliveredCount { get => deliveredCount; private set => SetProperty(ref deliveredCount, value); }

	public string FailedCount { get => failedCount; private set => SetProperty(ref failedCount, value); }

	public AsyncRelayCommand LoadCommand { get; }

	public AsyncRelayCommand GoToShipmentsCommand { get; }

	public AsyncRelayCommand GoToNewShipmentCommand { get; }

	public AsyncRelayCommand GoToSettingsCommand { get; }

	// Each card is the totalCount of GET /api/v2/shipments with a status
	// filter and one item per page; the API has no summary endpoint and no
	// creation date, so "All shipments" replaces "Shipments today".
	private Task LoadAsync() => RunAsync(async () =>
	{
		var counts = await Task.WhenAll(
			CountAsync(null),
			CountAsync(ShipmentStatus.InTransit),
			CountAsync(ShipmentStatus.Delivered),
			CountAsync(ShipmentStatus.Failed));
		AllCount = counts[0];
		InTransitCount = counts[1];
		DeliveredCount = counts[2];
		FailedCount = counts[3];
	});

	private async Task<string> CountAsync(ShipmentStatus? status) =>
		(await dataService.ListShipmentsAsync(1, 1, status, city: null)).TotalCount.ToString(CultureInfo.CurrentCulture);
}
