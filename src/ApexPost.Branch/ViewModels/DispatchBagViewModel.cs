using System.Collections.ObjectModel;
using ApexPost.Branch.Data;
using ApexPost.Client;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

// The dispatch bag (UC3), opened by route (dispatch-bag) from the dashboard.
// Staff scan parcel after parcel without leaving the page; each tracking
// number is checked and added to the bag list, grouped by destination city.
//
// The rules (decision D7): the limit comes from Settings (20 by default);
// when the bag is full, further parcels are refused with a message; a
// tracking number already in the bag is refused; a tracking number the API
// does not know (404) is refused. "Close bag" passes the DispatchBag object to
// the summary page by route.
//
// Two ways to scan: the panel on this page, continuously, and the one scanner
// page for a single parcel (scanner?purpose=bag, with the bag's counter). The
// scanner returns the value with GoToAsync("..", parameters) and it goes
// through the same checks as a scan on this page.
public sealed partial class DispatchBagViewModel : ViewModelBase, IQueryAttributable
{
	// A tracking number returned by the scanner page, added once this page has
	// appeared again (its Appearing restarts the scan panel and its status).
	private string? returnedScan;

	private readonly IShipmentDataService dataService;
	private readonly StaffSession session;

	public DispatchBagViewModel(IShipmentDataService dataService, StaffSession session)
	{
		this.dataService = dataService;
		this.session = session;
		Scan = new ScanSession(AddAsync);
		Bag = new DispatchBag(session.Current.StaffId, BranchPreferences.BagLimit);
		Groups = [];
	}

	public ScanSession Scan { get; }

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(CountText), nameof(FillRatio))]
	[NotifyCanExecuteChangedFor(nameof(CloseBagCommand))]
	public partial DispatchBag Bag { get; private set; }

	// The bag list, grouped by destination city. Replaced by a new collection
	// with the same groups each time the page comes back (StartAsync): on
	// Windows the grouped CollectionView otherwise keeps a wrong empty state
	// after the page was hidden (the EmptyView shown over parcels, or missing
	// for a new, empty bag).
	[ObservableProperty]
	public partial ObservableCollection<BagGroup> Groups { get; private set; }

	// False until the page has appeared once.
	private bool hasAppeared;

	// The live counter, such as "7 / 20".
	public string CountText => $"{Bag.Count} / {Bag.Limit}";

	// How full the bag is, 0 to 1: the counter's colour (BagFillToColorConverter)
	// and the progress bar.
	public double FillRatio => (double)Bag.Count / Bag.Limit;

	protected override void OnBusyChanged()
	{
		CloseBagCommand.NotifyCanExecuteChanged();
		OpenScannerCommand.NotifyCanExecuteChanged();
	}

	public void ApplyQueryAttributes(IDictionary<string, object> query)
	{
		if (query.TryGetValue(Routes.ScannedValue, out var value) && value is string trackingNumber)
			returnedScan = trackingNumber;
	}

	// Run when the page appears, also when it comes back from the scanner page.
	[RelayCommand]
	private async Task StartAsync()
	{
		if (hasAppeared)
			Groups = new ObservableCollection<BagGroup>(Groups);
		hasAppeared = true;

		await Scan.StartAsync("Scan each parcel for this bag.");
		if (returnedScan is { } trackingNumber)
		{
			returnedScan = null;
			await AddAsync(trackingNumber);
		}
	}

	// The one scanner page in bag mode, with the bag's counter.
	[RelayCommand(CanExecute = nameof(IsIdle))]
	private Task OpenScannerAsync() => Shell.Current.GoToAsync(Routes.ScanForBag(Bag.Count, Bag.Limit));

	private bool IsIdle() => !IsBusy;

	// Run when the page disappears.
	[RelayCommand]
	private void Stop() => Scan.Stop();

	// One scanned or typed tracking number. While a lookup runs, a new scan is
	// ignored; the camera reports the label again a moment later.
	private async Task AddAsync(string trackingNumber)
	{
		if (IsBusy)
			return;

		if (Bag.IsFull)
		{
			await Scan.RejectAsync($"The bag is full ({Bag.Limit} parcels). Close it before adding {trackingNumber}.");
			return;
		}

		if (Bag.Contains(trackingNumber))
		{
			Bag.RejectDuplicate();
			await Scan.RejectAsync($"{trackingNumber} is already in this bag.");
			return;
		}

		// GET /api/v2/shipments/{trackingNumber}: only known shipments go in.
		ShipmentResponse? shipment = null;
		var unknown = false;
		if (!await RunAsync(async () => shipment = await dataService.GetShipmentAsync(trackingNumber), error => unknown = error.Status == 404)
			|| shipment is null)
		{
			await Scan.RejectAsync(unknown
				? $"{trackingNumber} is not a known shipment. It was not added."
				: $"{trackingNumber} was not added: {ErrorMessage}");
			return;
		}

		var item = BagItem.From(shipment);
		Bag.Add(item);
		GroupFor(item.City).Add(item);
		OnPropertyChanged(nameof(CountText));
		OnPropertyChanged(nameof(FillRatio));
		CloseBagCommand.NotifyCanExecuteChanged();
		await Scan.AcceptAsync($"Added {item.TrackingNumber} (to {item.City}). {Bag.Count} of {Bag.Limit}.");
	}

	private bool CanCloseBag() => !IsBusy && Bag.Count > 0;

	// Passes the bag itself to the summary page (a complex object by route,
	// decision D6), then starts a new, empty bag on this page.
	[RelayCommand(CanExecute = nameof(CanCloseBag))]
	private async Task CloseBagAsync()
	{
		var closed = Bag;
		closed.Close();
		await Shell.Current.GoToAsync(Routes.BagSummary, new ShellNavigationQueryParameters { [Routes.Bag] = closed });
		Groups.Clear();
		Bag = new DispatchBag(session.Current.StaffId, BranchPreferences.BagLimit);
		Scan.StatusText = "New bag. Scan each parcel for this bag.";
	}

	// The group for a city, created (in alphabetical order) on its first parcel.
	private BagGroup GroupFor(string city)
	{
		var group = Groups.FirstOrDefault(g => string.Equals(g.City, city, StringComparison.OrdinalIgnoreCase));
		if (group is not null)
			return group;

		group = new BagGroup(city);
		var index = 0;
		while (index < Groups.Count && string.Compare(Groups[index].City, city, StringComparison.OrdinalIgnoreCase) < 0)
			index++;
		Groups.Insert(index, group);
		return group;
	}
}
