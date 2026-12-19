using System.Collections.ObjectModel;
using ApexPost.Branch.Data;
using ApexPost.Branch.Mvvm;
using ApexPost.Branch.Views;
using ApexPost.Client;

namespace ApexPost.Branch.ViewModels;

// Shipment details screen: the shipment, its scan history, and the
// "Overview / Scan history" switch (content switching).
public sealed class ShipmentDetailsViewModel : ViewModelBase
{
	private readonly IShipmentDataService dataService;
	private ShipmentResponse shipment;
	private bool isScansSelected;

	// The selected shipment is passed in through the constructor; LoadCommand
	// then reads the current version and its scans from the data service.
	public ShipmentDetailsViewModel(IShipmentDataService dataService, ShipmentResponse shipment)
	{
		this.dataService = dataService;
		this.shipment = shipment;
		LoadCommand = new AsyncRelayCommand(LoadAsync);
		ShowOverviewCommand = new RelayCommand(() => IsScansSelected = false);
		ShowScansCommand = new RelayCommand(() => IsScansSelected = true);
		EditCommand = new AsyncRelayCommand(EditAsync, () => !IsBusy);
	}

	public ShipmentResponse Shipment { get => shipment; private set => SetProperty(ref shipment, value); }

	public ObservableCollection<ScanResponse> Scans { get; } = [];

	// False: the content host shows the overview; true: the scan history.
	public bool IsScansSelected { get => isScansSelected; private set => SetProperty(ref isScansSelected, value); }

	public AsyncRelayCommand LoadCommand { get; }

	public RelayCommand ShowOverviewCommand { get; }

	public RelayCommand ShowScansCommand { get; }

	public AsyncRelayCommand EditCommand { get; }

	protected override void OnBusyChanged() => EditCommand.RaiseCanExecuteChanged();

	// GET /api/v2/shipments/{trackingNumber} and GET .../scans
	private Task LoadAsync() => RunAsync(async () =>
	{
		var current = dataService.GetShipmentAsync(Shipment.TrackingNumber);
		var history = dataService.GetScansAsync(Shipment.TrackingNumber);
		await Task.WhenAll(current, history);
		Shipment = current.Result;
		Scans.Clear();
		foreach (var scan in history.Result)
			Scans.Add(scan);
	});

	// Stack navigation: the edit page is pushed with the shipment passed
	// through its ViewModel's constructor.
	private Task EditAsync() =>
		Shell.Current.Navigation.PushAsync(new ShipmentEditPage(new ShipmentEditViewModel(dataService, Shipment)));
}
