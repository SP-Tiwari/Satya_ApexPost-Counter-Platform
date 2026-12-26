using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

// The find scanner (UC1), opened by route: scanner?purpose=find. It reads one
// tracking number, from the camera or typed, and returns it to the page that
// opened it: GoToAsync("..", parameters) goes back one page and hands the
// value to that page's ViewModel (IQueryAttributable). The scanner never
// decides what happens to the value. The camera, torch, feedback and manual
// entry are the shared ScanSession.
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
		_ => "Scan a label"
	};

	public void ApplyQueryAttributes(IDictionary<string, object> query)
	{
		if (query.TryGetValue(Routes.Purpose, out var value) && value is string purpose)
			Purpose = purpose;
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
