using System.Collections.ObjectModel;
using ApexPost.Branch.Data;
using ApexPost.Client;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

// Shipment details screen: the shipment, its scan history, its printable
// label (UC4), and the "Overview / Scan history / Label" switch (content
// switching).
//
// Reached by route: shipment-details?trackingNumber=APX-12345678. Only the
// tracking number is passed; LoadCommand then reads the current shipment and
// its scans from the API, so the page never shows an out-of-date copy.
public sealed partial class ShipmentDetailsViewModel : ViewModelBase, IQueryAttributable
{
	private readonly IShipmentDataService dataService;

	public ShipmentDetailsViewModel(IShipmentDataService dataService)
	{
		this.dataService = dataService;
		TrackingNumber = string.Empty;
	}

	[ObservableProperty]
	public partial string TrackingNumber { get; private set; }

	// Null until the first load completes.
	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(EditCommand))]
	public partial ShipmentResponse? Shipment { get; private set; }

	public ObservableCollection<ScanResponse> Scans { get; } = [];

	// Which section the content host shows: one DataTrigger per section, each
	// on its own flag (a trigger cannot override a local Content value).
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(IsOverviewSelected))]
	public partial bool IsScansSelected { get; private set; }

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(IsOverviewSelected))]
	public partial bool IsLabelSelected { get; private set; }

	public bool IsOverviewSelected => !IsScansSelected && !IsLabelSelected;

	// The label's codes (UC4), drawn the first time the label is shown.
	[ObservableProperty]
	public partial ImageSource? QrCodeImage { get; private set; }

	[ObservableProperty]
	public partial ImageSource? BarcodeImage { get; private set; }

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
	});

	[RelayCommand]
	private void ShowOverview() => Show(scans: false, label: false);

	[RelayCommand]
	private void ShowScans() => Show(scans: true, label: false);

	// Twice the size they are shown at, so they stay sharp on a high-density
	// screen and when printed.
	[RelayCommand]
	private async Task ShowLabelAsync()
	{
		Show(scans: false, label: true);
		QrCodeImage ??= await LabelImages.CreateAsync(TrackingNumber, ZXing.Net.Maui.BarcodeFormat.QrCode, 400, 400);
		BarcodeImage ??= await LabelImages.CreateAsync(TrackingNumber, ZXing.Net.Maui.BarcodeFormat.Code128, 640, 192);
	}

	private void Show(bool scans, bool label)
	{
		IsScansSelected = scans;
		IsLabelSelected = label;
	}

	// Opens the edit page by route with the tracking number.
	[RelayCommand(CanExecute = nameof(CanEdit))]
	private Task EditAsync() => Shell.Current.GoToAsync(Routes.ShipmentEditFor(TrackingNumber));

	private bool CanEdit() => !IsBusy && Shipment is not null;
}
