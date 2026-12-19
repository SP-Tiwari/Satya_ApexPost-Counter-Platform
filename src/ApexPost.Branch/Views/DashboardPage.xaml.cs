using System.Globalization;
using ApexPost.Branch.Data;
using ApexPost.Client;

namespace ApexPost.Branch.Views;

// Week 7: the page's behaviour is in code-behind for now; Milestone 3 moves it
// into DashboardViewModel.
public partial class DashboardPage : ContentPage
{
	private readonly IShipmentDataService dataService;
	private readonly StaffTokenResponse staff;

	public DashboardPage(IShipmentDataService dataService, StaffTokenResponse staff)
	{
		InitializeComponent();
		this.dataService = dataService;
		this.staff = staff;
		GreetingLabel.Text = $"Hello, {staff.Name}";
		RoleLabel.Text = staff.Role == "Admin"
			? $"{staff.StaffId} · Administrator: can create, edit and delete shipments"
			: $"{staff.StaffId} · Read-only: can view shipments";
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		await LoadCountsAsync();
	}

	// Each card is the totalCount of GET /api/v2/shipments with a status
	// filter and one item per page; the API has no summary endpoint and no
	// creation date, so "All shipments" replaces "Shipments today".
	private async Task LoadCountsAsync()
	{
		if (BusyIndicator.IsRunning)
			return;

		BusyIndicator.IsRunning = BusyIndicator.IsVisible = true;
		ErrorRow.IsVisible = false;
		try
		{
			var counts = await Task.WhenAll(
				CountAsync(null),
				CountAsync(ShipmentStatus.InTransit),
				CountAsync(ShipmentStatus.Delivered),
				CountAsync(ShipmentStatus.Failed));
			AllCard.Value = counts[0];
			InTransitCard.Value = counts[1];
			DeliveredCard.Value = counts[2];
			FailedCard.Value = counts[3];
		}
		catch (Exception exception)
		{
			var error = ApiError.From(exception);
			if (error.IsSessionExpired)
			{
				((App)Application.Current!).ShowSignIn(ApiError.SessionExpiredMessage);
				return;
			}
			ErrorLabel.Text = error.Message;
			ErrorRow.IsVisible = true;
		}
		finally
		{
			BusyIndicator.IsRunning = BusyIndicator.IsVisible = false;
		}
	}

	private async Task<string> CountAsync(ShipmentStatus? status) =>
		(await dataService.ListShipmentsAsync(1, 1, status, city: null)).TotalCount.ToString(CultureInfo.CurrentCulture);

	private async void OnRetryClicked(object? sender, EventArgs e) => await LoadCountsAsync();

	private async void OnShipmentsClicked(object? sender, EventArgs e) =>
		await Navigation.PushAsync(new ShipmentsPage(dataService));

	private async void OnNewShipmentClicked(object? sender, EventArgs e) =>
		await Navigation.PushAsync(new ShipmentEditPage(dataService, shipment: null));

	private async void OnSettingsClicked(object? sender, EventArgs e) =>
		await Navigation.PushAsync(new SettingsPage(staff));
}
