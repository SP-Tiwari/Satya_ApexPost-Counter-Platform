using System.Collections.ObjectModel;
using ApexPost.Client;

namespace ApexPost.Branch.Views;

public partial class ShipmentScansView : ContentView
{
	// Cleared and refilled, so the list updates in place and shows its
	// EmptyView for a shipment with no scans.
	private readonly ObservableCollection<ScanResponse> scans = [];

	public ShipmentScansView()
	{
		InitializeComponent();
		ScansView.ItemsSource = scans;
	}

	// Week 7: the details page hands the scans over; Milestone 3 binds them
	// from the ViewModel instead.
	public void ShowScans(IReadOnlyList<ScanResponse> latest)
	{
		scans.Clear();
		foreach (var scan in latest)
			scans.Add(scan);
	}
}
