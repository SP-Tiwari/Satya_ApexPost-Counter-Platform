using System.Collections.ObjectModel;
using ApexPost.Branch.Data;
using ApexPost.Client;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

// Shipments list screen: the exact tracking-number lookup, the city filter,
// the status chips, paging and opening a shipment. It is also where the
// global Scan action's scanner returns its result (Routes.ScanToFind).
public sealed partial class ShipmentsViewModel : ViewModelBase, IQueryAttributable
{
	private const int PageSize = 10;

	private readonly IShipmentDataService dataService;
	private string? appliedCity;
	private StatusFilterOption selectedFilter;

	// A tracking number returned by the scanner, looked up when the page
	// appears again.
	private bool findScannedValue;

	public ShipmentsViewModel(IShipmentDataService dataService)
	{
		this.dataService = dataService;
		StatusFilters = [new StatusFilterOption(null), .. Enum.GetValues<ShipmentStatus>().Select(status => new StatusFilterOption(status))];
		selectedFilter = StatusFilters[0];
		selectedFilter.IsSelected = true;
		TrackingNumber = string.Empty;
		City = string.Empty;
		Summary = string.Empty;
		CurrentPage = 1;
		TotalPages = 1;
	}

	// The current page of shipments. One collection for the screen's life: it
	// is cleared and refilled, so the CollectionView updates in place.
	public ObservableCollection<ShipmentResponse> Shipments { get; } = [];

	public ObservableCollection<StatusFilterOption> StatusFilters { get; }

	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(FindCommand))]
	public partial string TrackingNumber { get; set; }

	[ObservableProperty]
	public partial string City { get; set; }

	// Two-way bound to the CollectionView's SelectedItem.
	[ObservableProperty]
	public partial ShipmentResponse? SelectedShipment { get; set; }

	[ObservableProperty]
	public partial string Summary { get; private set; }

	// PageText is computed from these two, so it is announced with them.
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(PageText))]
	[NotifyCanExecuteChangedFor(nameof(PreviousPageCommand), nameof(NextPageCommand))]
	public partial int CurrentPage { get; private set; }

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(PageText))]
	[NotifyCanExecuteChangedFor(nameof(NextPageCommand))]
	public partial int TotalPages { get; private set; }

	public string PageText => $"Page {CurrentPage} of {TotalPages}";

	// The scanner's result, returned with GoToAsync("..", parameters). The
	// page appears straight after, and LoadCommand then finds the shipment.
	public void ApplyQueryAttributes(IDictionary<string, object> query)
	{
		if (query.TryGetValue(Routes.ScannedValue, out var value) && value is string scanned)
		{
			TrackingNumber = scanned;
			findScannedValue = true;
		}
	}

	protected override void OnBusyChanged()
	{
		FindCommand.NotifyCanExecuteChanged();
		ApplyCityCommand.NotifyCanExecuteChanged();
		ClearFiltersCommand.NotifyCanExecuteChanged();
		PreviousPageCommand.NotifyCanExecuteChanged();
		NextPageCommand.NotifyCanExecuteChanged();
	}

	// Run when the page appears (EventToCommandBehavior) and by Retry. It
	// loads the list; back from the scanner with a tracking number, it then
	// finds that shipment (UC1). The list is loaded first because the scanner
	// can be opened from any page, so this page may not have loaded it yet.
	[RelayCommand]
	private async Task LoadAsync()
	{
		await LoadPageAsync();
		if (!findScannedValue)
			return;

		findScannedValue = false;
		await FindTrackingNumberAsync(offerCreate: true);
	}

	// GET /api/v2/shipments?page=&pageSize=&status=&city=
	private Task LoadPageAsync() => RunAsync(async () =>
	{
		var result = await dataService.ListShipmentsAsync(CurrentPage, PageSize, selectedFilter.Status, appliedCity);
		TotalPages = Math.Max(1, (int)Math.Ceiling(result.TotalCount / (double)PageSize));
		Shipments.Clear();
		foreach (var shipment in result.Items)
			Shipments.Add(shipment);
		Summary = $"{result.TotalCount} shipment(s)";
	});

	// The Find button: GET /api/v2/shipments/{trackingNumber}, an exact lookup
	// that opens the shipment, or shows "Shipment not found."
	[RelayCommand(CanExecute = nameof(CanFind))]
	private Task FindAsync() => FindTrackingNumberAsync(offerCreate: false);

	// For a scanned label (UC1), a 404 also offers to create the shipment, on
	// the edit page with the tracking number pre-filled by a query parameter.
	private async Task FindTrackingNumberAsync(bool offerCreate)
	{
		var trackingNumber = TrackingNumber.Trim();
		ShipmentResponse? found = null;
		var notFound = false;
		if (await RunAsync(async () => found = await dataService.GetShipmentAsync(trackingNumber), error => notFound = error.Status == 404)
			&& found is not null)
		{
			TrackingNumber = string.Empty;
			await Shell.Current.GoToAsync(Routes.ShipmentDetailsFor(found.TrackingNumber));
			return;
		}

		if (offerCreate && notFound
			&& await Shell.Current.DisplayAlertAsync(
				"Shipment not found",
				$"There is no shipment {trackingNumber} yet. Create it now?",
				"Create shipment",
				"Not now"))
		{
			TrackingNumber = string.Empty;
			await Shell.Current.GoToAsync(Routes.NewShipmentFor(trackingNumber));
		}
	}

	private bool CanFind() => !IsBusy && !string.IsNullOrWhiteSpace(TrackingNumber);

	[RelayCommand(CanExecute = nameof(IsIdle))]
	private Task ApplyCityAsync()
	{
		appliedCity = string.IsNullOrWhiteSpace(City) ? null : City.Trim();
		CurrentPage = 1;
		return LoadPageAsync();
	}

	[RelayCommand(CanExecute = nameof(IsIdle))]
	private Task ClearFiltersAsync()
	{
		City = string.Empty;
		appliedCity = null;
		Select(StatusFilters[0]);
		CurrentPage = 1;
		return LoadPageAsync();
	}

	// A sync command with no CanExecute, so a chip is never disabled: the
	// Disabled visual state and the selected-chip DataTrigger both set the
	// background, and a chip left the Disabled state grey. It starts
	// LoadCommand, which refuses to run twice at once; a tap during a load is
	// ignored.
	[RelayCommand]
	private void FilterStatus(StatusFilterOption? option)
	{
		if (IsBusy || option is null)
			return;
		Select(option);
		CurrentPage = 1;
		LoadCommand.Execute(null);
	}

	[RelayCommand(CanExecute = nameof(CanGoToPreviousPage))]
	private Task PreviousPageAsync() => GoToPageAsync(CurrentPage - 1);

	[RelayCommand(CanExecute = nameof(CanGoToNextPage))]
	private Task NextPageAsync() => GoToPageAsync(CurrentPage + 1);

	private bool CanGoToPreviousPage() => !IsBusy && CurrentPage > 1;

	private bool CanGoToNextPage() => !IsBusy && CurrentPage < TotalPages;

	// Run by the CollectionView's SelectionChanged event (EventToCommandBehavior).
	// Opens the shipment's details by route with its tracking number; the
	// details page reads the current version from the API. The selection is
	// cleared, so the same shipment can be opened again later; clearing it
	// raises SelectionChanged again, which is ignored while this command runs.
	[RelayCommand]
	private async Task OpenShipmentAsync()
	{
		var shipment = SelectedShipment;
		SelectedShipment = null;
		if (shipment is not null)
			await Shell.Current.GoToAsync(Routes.ShipmentDetailsFor(shipment.TrackingNumber));
	}

	[RelayCommand]
	private static Task NewShipmentAsync() => Shell.Current.GoToAsync("//newshipment");

	private bool IsIdle() => !IsBusy;

	private Task GoToPageAsync(int newPage)
	{
		CurrentPage = Math.Clamp(newPage, 1, TotalPages);
		return LoadPageAsync();
	}

	private void Select(StatusFilterOption option)
	{
		selectedFilter.IsSelected = false;
		selectedFilter = option;
		selectedFilter.IsSelected = true;
	}
}
