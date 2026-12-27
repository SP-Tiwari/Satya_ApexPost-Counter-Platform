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
public sealed partial class DispatchBagViewModel : ViewModelBase
{
	private readonly IShipmentDataService dataService;
	private readonly StaffSession session;

	public DispatchBagViewModel(IShipmentDataService dataService, StaffSession session)
	{
		this.dataService = dataService;
		this.session = session;
		Scan = new ScanSession(AddAsync);
		Bag = new DispatchBag(session.Current.StaffId, BranchPreferences.BagLimit);
	}

	public ScanSession Scan { get; }

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(CountText), nameof(FillRatio))]
	[NotifyCanExecuteChangedFor(nameof(CloseBagCommand))]
	public partial DispatchBag Bag { get; private set; }

	// The bag list, grouped by destination city.
	public ObservableCollection<BagGroup> Groups { get; } = [];

	// The live counter, such as "7 / 20".
	public string CountText => $"{Bag.Count} / {Bag.Limit}";

	// How full the bag is, 0 to 1: the counter's colour (BagFillToColorConverter)
	// and the progress bar.
	public double FillRatio => (double)Bag.Count / Bag.Limit;

	protected override void OnBusyChanged() => CloseBagCommand.NotifyCanExecuteChanged();

	// Run when the page appears.
	[RelayCommand]
	private Task StartAsync() => Scan.StartAsync("Scan each parcel for this bag.");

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
