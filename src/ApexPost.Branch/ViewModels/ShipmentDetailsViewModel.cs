using System.Collections.ObjectModel;
using ApexPost.Branch.Data;
using ApexPost.Client;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

// Shipment details screen: the shipment, its scan history, the
// "Overview / Scan history" switch (content switching), its latest counter
// intake (UC2), and the way to its printable label (UC4, the label route).
//
// Reached by route: shipment-details?trackingNumber=APX-12345678. Only the
// tracking number is passed; LoadCommand then reads the current shipment and
// its scans from the API, so the page never shows an out-of-date copy.
public sealed partial class ShipmentDetailsViewModel : ViewModelBase, IQueryAttributable
{
	private readonly IShipmentDataService dataService;
	private readonly IntakeStore intakeStore;

	public ShipmentDetailsViewModel(IShipmentDataService dataService, IntakeStore intakeStore)
	{
		this.dataService = dataService;
		this.intakeStore = intakeStore;
		TrackingNumber = string.Empty;
	}

	// The latest counter intake of this shipment (UC2), from the device.
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(IntakeSummary))]
	public partial IntakeRecord? LatestIntake { get; private set; }

	public string IntakeSummary => LatestIntake is { } intake
		? $"{intake.ReceivedAt:g} by {intake.StaffId} · {intake.Condition}"
		: string.Empty;

	[ObservableProperty]
	public partial string TrackingNumber { get; private set; }

	// Null until the first load completes.
	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(EditCommand), nameof(ReceiveCommand))]
	public partial ShipmentResponse? Shipment { get; private set; }

	public ObservableCollection<ScanResponse> Scans { get; } = [];

	// Which section the content host shows: one DataTrigger per section, each
	// on its own flag (a trigger cannot override a local Content value), so
	// the overview has a flag of its own too.
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(IsOverviewSelected))]
	public partial bool IsScansSelected { get; private set; }

	public bool IsOverviewSelected => !IsScansSelected;

	// The Shell passes the route's query parameters here before the page
	// appears. A navigation back to this page without parameters leaves the
	// tracking number as it is.
	public void ApplyQueryAttributes(IDictionary<string, object> query)
	{
		if (query.TryGetValue(Routes.TrackingNumber, out var value) && value is string trackingNumber)
			TrackingNumber = trackingNumber;
	}

	protected override void OnBusyChanged()
	{
		EditCommand.NotifyCanExecuteChanged();
		ReceiveCommand.NotifyCanExecuteChanged();
	}

	// GET /api/v2/shipments/{trackingNumber} and GET .../scans, each time the
	// page appears (first visit, or back from the edit page).
	[RelayCommand]
	private Task LoadAsync() => RunAsync(async () =>
	{
		var current = dataService.GetShipmentAsync(TrackingNumber);
		var history = dataService.GetScansAsync(TrackingNumber);
		await Task.WhenAll(current, history);
		Shipment = current.Result;
		Scans.Clear();
		foreach (var scan in history.Result)
			Scans.Add(scan);
		LatestIntake = await intakeStore.GetLatestAsync(TrackingNumber);
	});

	// Counter intake (UC2) by route; back here, the page shows the new intake.
	[RelayCommand(CanExecute = nameof(CanEdit))]
	private Task ReceiveAsync() => Shell.Current.GoToAsync(Routes.IntakeFor(TrackingNumber));

	[RelayCommand]
	private void ShowOverview() => IsScansSelected = false;

	[RelayCommand]
	private void ShowScans() => IsScansSelected = true;

	// The printable label (UC4) by route: label?trackingNumber=...
	[RelayCommand]
	private Task OpenLabelAsync() => Shell.Current.GoToAsync(Routes.LabelFor(TrackingNumber));

	// Opens the edit page by route with the tracking number.
	[RelayCommand(CanExecute = nameof(CanEdit))]
	private Task EditAsync() => Shell.Current.GoToAsync(Routes.ShipmentEditFor(TrackingNumber));

	private bool CanEdit() => !IsBusy && Shipment is not null;
}
