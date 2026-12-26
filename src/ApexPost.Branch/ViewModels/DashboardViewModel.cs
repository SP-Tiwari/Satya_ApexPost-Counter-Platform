using System.Globalization;
using ApexPost.Branch.Data;
using ApexPost.Client;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

// Dashboard screen: the four statistic cards and the quick actions.
public sealed partial class DashboardViewModel : ViewModelBase
{
	private const string NotLoaded = "–";

	private readonly IShipmentDataService dataService;

	public DashboardViewModel(IShipmentDataService dataService, StaffSession session)
	{
		this.dataService = dataService;
		var staff = session.Current;
		Greeting = $"Hello, {staff.Name}";
		RoleText = staff.Role == "Admin"
			? $"{staff.StaffId} · Administrator: can create, edit and delete shipments"
			: $"{staff.StaffId} · Read-only: can view shipments";
		AllCount = InTransitCount = DeliveredCount = FailedCount = NotLoaded;
	}

	public string Greeting { get; }

	public string RoleText { get; }

	[ObservableProperty]
	public partial string AllCount { get; private set; }

	[ObservableProperty]
	public partial string InTransitCount { get; private set; }

	[ObservableProperty]
	public partial string DeliveredCount { get; private set; }

	[ObservableProperty]
	public partial string FailedCount { get; private set; }

	// Each card is the totalCount of GET /api/v2/shipments with a status
	// filter and one item per page; the API has no summary endpoint and no
	// creation date, so "All shipments" replaces "Shipments today".
	[RelayCommand]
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

	// Quick actions go to the flyout routes with absolute Shell routes.
	[RelayCommand]
	private static Task GoToShipmentsAsync() => Shell.Current.GoToAsync("//shipments");

	[RelayCommand]
	private static Task GoToNewShipmentAsync() => Shell.Current.GoToAsync("//newshipment");

	[RelayCommand]
	private static Task GoToSettingsAsync() => Shell.Current.GoToAsync("//settings");

	// The dispatch bag (UC3) is a registered route, pushed on top of the
	// dashboard; Done on its summary comes back here ("../..").
	[RelayCommand]
	private static Task GoToDispatchBagAsync() => Shell.Current.GoToAsync(Routes.DispatchBag);

	// The branch finder (UC6), also pushed on top of the dashboard.
	[RelayCommand]
	private static Task GoToBranchFinderAsync() => Shell.Current.GoToAsync(Routes.BranchFinder);

	// The end-of-day report (UC7) and the CSV import (UC5), pushed likewise.
	[RelayCommand]
	private static Task GoToDayReportAsync() => Shell.Current.GoToAsync(Routes.DayReport);

	[RelayCommand]
	private static Task GoToCsvImportAsync() => Shell.Current.GoToAsync(Routes.CsvImport);

	private async Task<string> CountAsync(ShipmentStatus? status) =>
		(await dataService.ListShipmentsAsync(1, 1, status, city: null)).TotalCount.ToString(CultureInfo.CurrentCulture);
}
