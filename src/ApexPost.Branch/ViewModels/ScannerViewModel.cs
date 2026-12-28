using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

// The one scanner page, opened by route for three purposes:
// scanner?purpose=find (the global Scan action, UC1), scanner?purpose=intake
// (the intake page checks the parcel's label, UC2) and
// scanner?purpose=bag&bagCount=3&bagLimit=20 (one parcel for the dispatch bag,
// UC3, with the bag's counter shown). It reads one tracking number, from the
// camera or typed, and returns it to the page that opened it:
// GoToAsync("..", parameters) goes back one page and hands the value to that
// page's ViewModel (IQueryAttributable). The scanner never decides what
// happens to the value. The camera, torch, feedback and manual entry are the
// shared ScanSession.
public sealed partial class ScannerViewModel : ViewModelBase, IQueryAttributable
{
	public ScannerViewModel()
	{
		Purpose = Routes.PurposeFind;
		Scan = new ScanSession(ReturnAsync);
	}

	public ScanSession Scan { get; }

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(Heading))]
	public partial string Purpose { get; private set; }

	public string Heading => Purpose switch
	{
		Routes.PurposeFind => "Scan to find a shipment",
		Routes.PurposeIntake => "Scan the parcel's label",
		Routes.PurposeBag => "Scan a parcel for the bag",
		_ => "Scan a label"
	};

	// Bag mode only: the bag's counter, such as "In this bag: 3 of 20".
	[ObservableProperty]
	public partial string? BagCounterText { get; private set; }

	public void ApplyQueryAttributes(IDictionary<string, object> query)
	{
		if (query.TryGetValue(Routes.Purpose, out var value) && value is string purpose)
			Purpose = purpose;

		BagCounterText = Purpose == Routes.PurposeBag
			&& query.TryGetValue(Routes.BagCount, out var count) && int.TryParse(count as string, out var parcels)
			&& query.TryGetValue(Routes.BagLimit, out var limit) && int.TryParse(limit as string, out var maximum)
				? $"In this bag: {parcels} of {maximum}"
				: null;
	}

	// Run when the page appears: camera access is asked for now, the moment
	// it is needed.
	[RelayCommand]
	private Task StartAsync() => Scan.StartAsync("Point the camera at the label's QR code or barcode.");

	// Run when the page disappears.
	[RelayCommand]
	private void Stop() => Scan.Stop();

	[RelayCommand]
	private static Task CancelAsync() => Shell.Current.GoToAsync("..");

	// A tracking number was read: a green flash, then back to the page that
	// opened the scanner, with the value. Shell navigation query parameters
	// are single-use: they are handed over once and not applied again on a
	// later navigation to that page.
	private async Task ReturnAsync(string trackingNumber)
	{
		Scan.Pause();
		await Scan.AcceptAsync($"Read {trackingNumber}");
		await Shell.Current.GoToAsync("..", new ShellNavigationQueryParameters { [Routes.ScannedValue] = trackingNumber });
	}
}
