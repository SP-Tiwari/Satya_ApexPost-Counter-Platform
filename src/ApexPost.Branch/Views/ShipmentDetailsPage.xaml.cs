using ApexPost.Branch.Data;
using ApexPost.Client;

namespace ApexPost.Branch.Views;

// Week 7: the page's behaviour is in code-behind for now; Milestone 3 moves it
// into ShipmentDetailsViewModel.
public partial class ShipmentDetailsPage : ContentPage
{
	private readonly IShipmentDataService dataService;
	private readonly ShipmentOverviewView overviewView = new();
	private readonly ShipmentScansView scansView = new();
	private ShipmentResponse shipment;

	// The selected shipment is passed through the constructor.
	public ShipmentDetailsPage(IShipmentDataService dataService, ShipmentResponse shipment)
	{
		InitializeComponent();
		this.dataService = dataService;
		this.shipment = shipment;
		Show(shipment);
		SwitchTo(overviewView);
	}

	// Read again each time the page appears, so it shows the API's current
	// data after an edit.
	protected override async void OnAppearing()
	{
		base.OnAppearing();
		await LoadAsync();
	}

	private async Task LoadAsync()
	{
		if (BusyIndicator.IsRunning)
			return;

		SetBusy(true);
		MessageLabel.Text = string.Empty;
		RetryButton.IsVisible = false;
		try
		{
			var current = dataService.GetShipmentAsync(shipment.TrackingNumber);
			var scans = dataService.GetScansAsync(shipment.TrackingNumber);
			await Task.WhenAll(current, scans);
			shipment = current.Result;
			Show(shipment);
			scansView.ShowScans(scans.Result);
		}
		catch (Exception exception)
		{
			var error = ApiError.From(exception);
			if (error.IsSessionExpired)
			{
				((App)Application.Current!).ShowSignIn(ApiError.SessionExpiredMessage);
				return;
			}
			MessageLabel.Text = error.Message;
			RetryButton.IsVisible = error.IsNetworkFailure;
		}
		finally
		{
			SetBusy(false);
		}
	}

	private void Show(ShipmentResponse current)
	{
		HeaderGrid.BindingContext = current;
		overviewView.BindingContext = current;
	}

	private void OnOverviewClicked(object? sender, EventArgs e) => SwitchTo(overviewView);

	private void OnScansClicked(object? sender, EventArgs e) => SwitchTo(scansView);

	// Content switching: the host shows one view at a time; the active tab
	// is filled, the other outlined.
	private void SwitchTo(View view)
	{
		ContentHost.Content = view;
		var overviewActive = view == overviewView;
		OverviewTab.Style = (Style)Application.Current!.Resources[overviewActive ? "BaseButtonStyle" : "SecondaryButtonStyle"];
		ScansTab.Style = (Style)Application.Current!.Resources[overviewActive ? "SecondaryButtonStyle" : "BaseButtonStyle"];
	}

	private async void OnRetryClicked(object? sender, EventArgs e) => await LoadAsync();

	private async void OnEditClicked(object? sender, EventArgs e) =>
		await Navigation.PushAsync(new ShipmentEditPage(dataService, shipment));

	private void SetBusy(bool busy) => BusyIndicator.IsRunning = BusyIndicator.IsVisible = busy;
}
