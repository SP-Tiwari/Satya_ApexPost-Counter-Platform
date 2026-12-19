using System.Collections.ObjectModel;
using ApexPost.Branch.Data;
using ApexPost.Branch.Mvvm;
using ApexPost.Branch.Views;
using ApexPost.Client;

namespace ApexPost.Branch.ViewModels;

// Shipments list screen: the exact tracking-number lookup, the city filter,
// the status chips, paging and opening a shipment.
public sealed class ShipmentsViewModel : ViewModelBase
{
	private const int PageSize = 10;

	private readonly IShipmentDataService dataService;
	private string trackingNumber = string.Empty;
	private string city = string.Empty;
	private string? appliedCity;
	private StatusFilterOption selectedFilter;
	private int page = 1;
	private int totalPages = 1;
	private string summary = string.Empty;
	private ShipmentResponse? selectedShipment;

	public ShipmentsViewModel(IShipmentDataService dataService)
	{
		this.dataService = dataService;
		StatusFilters = [new StatusFilterOption(null), .. Enum.GetValues<ShipmentStatus>().Select(status => new StatusFilterOption(status))];
		selectedFilter = StatusFilters[0];
		selectedFilter.IsSelected = true;

		LoadCommand = new AsyncRelayCommand(LoadAsync);
		FindCommand = new AsyncRelayCommand(FindAsync, () => !IsBusy && !string.IsNullOrWhiteSpace(TrackingNumber));
		ApplyCityCommand = new AsyncRelayCommand(ApplyCityAsync, () => !IsBusy);
		ClearFiltersCommand = new AsyncRelayCommand(ClearFiltersAsync, () => !IsBusy);
		// A RelayCommand with no CanExecute, so a chip is never disabled: the
		// Disabled visual state and the selected-chip DataTrigger both set the
		// background, and a chip left the Disabled state grey. It starts
		// LoadCommand, which has its own guard against running twice; a tap
		// during a load is ignored.
		FilterStatusCommand = new RelayCommand(FilterStatus);
		PreviousPageCommand = new AsyncRelayCommand(() => GoToPageAsync(page - 1), () => !IsBusy && page > 1);
		NextPageCommand = new AsyncRelayCommand(() => GoToPageAsync(page + 1), () => !IsBusy && page < totalPages);
		OpenShipmentCommand = new AsyncRelayCommand(OpenShipmentAsync);
		NewShipmentCommand = new AsyncRelayCommand(() => Shell.Current.GoToAsync("//newshipment"));
	}

	// The current page of shipments. One collection for the screen's life: it
	// is cleared and refilled, so the CollectionView updates in place.
	public ObservableCollection<ShipmentResponse> Shipments { get; } = [];

	public ObservableCollection<StatusFilterOption> StatusFilters { get; }

	public string TrackingNumber
	{
		get => trackingNumber;
		set
		{
			if (SetProperty(ref trackingNumber, value))
				FindCommand.RaiseCanExecuteChanged();
		}
	}

	public string City { get => city; set => SetProperty(ref city, value); }

	// Two-way bound to the CollectionView's SelectedItem.
	public ShipmentResponse? SelectedShipment { get => selectedShipment; set => SetProperty(ref selectedShipment, value); }

	public string Summary { get => summary; private set => SetProperty(ref summary, value); }

	public string PageText => $"Page {page} of {totalPages}";

	public AsyncRelayCommand LoadCommand { get; }

	public AsyncRelayCommand FindCommand { get; }

	public AsyncRelayCommand ApplyCityCommand { get; }

	public AsyncRelayCommand ClearFiltersCommand { get; }

	public RelayCommand FilterStatusCommand { get; }

	public AsyncRelayCommand PreviousPageCommand { get; }

	public AsyncRelayCommand NextPageCommand { get; }

	// Bound to the CollectionView's SelectionChangedCommand: an item tap is
	// handled by a command, not by a code-behind event.
	public AsyncRelayCommand OpenShipmentCommand { get; }

	public AsyncRelayCommand NewShipmentCommand { get; }

	protected override void OnBusyChanged()
	{
		FindCommand.RaiseCanExecuteChanged();
		ApplyCityCommand.RaiseCanExecuteChanged();
		ClearFiltersCommand.RaiseCanExecuteChanged();
		PreviousPageCommand.RaiseCanExecuteChanged();
		NextPageCommand.RaiseCanExecuteChanged();
	}

	// GET /api/v2/shipments?page=&pageSize=&status=&city=
	private Task LoadAsync() => RunAsync(async () =>
	{
		var result = await dataService.ListShipmentsAsync(page, PageSize, selectedFilter.Status, appliedCity);
		totalPages = Math.Max(1, (int)Math.Ceiling(result.TotalCount / (double)PageSize));
		Shipments.Clear();
		foreach (var shipment in result.Items)
			Shipments.Add(shipment);
		Summary = $"{result.TotalCount} shipment(s)";
		OnPropertyChanged(nameof(PageText));
	});

	// GET /api/v2/shipments/{trackingNumber}: an exact lookup that opens the
	// shipment, or shows "Shipment not found."
	private async Task FindAsync()
	{
		ShipmentResponse? found = null;
		if (await RunAsync(async () => found = await dataService.GetShipmentAsync(TrackingNumber.Trim())) && found is not null)
		{
			TrackingNumber = string.Empty;
			await OpenShipmentAsync(found);
		}
	}

	private Task ApplyCityAsync()
	{
		appliedCity = string.IsNullOrWhiteSpace(City) ? null : City.Trim();
		page = 1;
		return LoadAsync();
	}

	private Task ClearFiltersAsync()
	{
		City = string.Empty;
		appliedCity = null;
		Select(StatusFilters[0]);
		page = 1;
		return LoadAsync();
	}

	private void FilterStatus(object? parameter)
	{
		if (IsBusy || parameter is not StatusFilterOption option)
			return;
		Select(option);
		page = 1;
		LoadCommand.Execute(null);
	}

	private Task GoToPageAsync(int newPage)
	{
		page = Math.Clamp(newPage, 1, totalPages);
		return LoadAsync();
	}

	// Stack navigation: the details page is pushed with the selected shipment
	// passed through its ViewModel's constructor. The selection is cleared, so
	// the same shipment can be opened again later.
	private async Task OpenShipmentAsync(object? parameter)
	{
		var shipment = parameter as ShipmentResponse ?? SelectedShipment;
		SelectedShipment = null;
		if (shipment is not null)
			await Shell.Current.Navigation.PushAsync(new ShipmentDetailsPage(new ShipmentDetailsViewModel(dataService, shipment)));
	}

	private void Select(StatusFilterOption option)
	{
		selectedFilter.IsSelected = false;
		selectedFilter = option;
		selectedFilter.IsSelected = true;
	}
}
