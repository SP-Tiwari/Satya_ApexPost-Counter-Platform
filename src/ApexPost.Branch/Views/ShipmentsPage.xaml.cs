using System.Collections.ObjectModel;
using ApexPost.Branch.Data;
using ApexPost.Client;

namespace ApexPost.Branch.Views;

// Week 7: the page's behaviour is in code-behind for now; Milestone 3 moves it
// into ShipmentsViewModel.
public partial class ShipmentsPage : ContentPage
{
	private const int PageSize = 10;

	private readonly IShipmentDataService dataService;
	// One collection for the page's lifetime: it is cleared and refilled, so the
	// CollectionView updates in place and shows its EmptyView when it is empty.
	private readonly ObservableCollection<ShipmentResponse> shipments = [];
	private int page = 1;
	private int totalPages = 1;
	private ShipmentStatus? status;
	private string? city;

	public ShipmentsPage(IShipmentDataService dataService)
	{
		InitializeComponent();
		this.dataService = dataService;
		ShipmentsView.ItemsSource = shipments;
		HighlightChip(string.Empty);
	}

	// The list is read again each time the page appears, so it shows the
	// API's current data after a shipment is created, edited or deleted.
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
		RetryButton.IsVisible = false;
		try
		{
			var result = await dataService.ListShipmentsAsync(page, PageSize, status, city);
			totalPages = Math.Max(1, (int)Math.Ceiling(result.TotalCount / (double)PageSize));
			shipments.Clear();
			foreach (var item in result.Items)
				shipments.Add(item);
			MessageLabel.Text = $"{result.TotalCount} shipment(s)";
			PageLabel.Text = $"Page {page} of {totalPages}";
			PreviousButton.IsEnabled = page > 1;
			NextButton.IsEnabled = page < totalPages;
		}
		catch (Exception exception)
		{
			ShowError(ApiError.From(exception));
		}
		finally
		{
			SetBusy(false);
		}
	}

	private async void OnFindClicked(object? sender, EventArgs e)
	{
		var trackingNumber = TrackingEntry.Text?.Trim();
		if (string.IsNullOrEmpty(trackingNumber) || BusyIndicator.IsRunning)
			return;

		SetBusy(true);
		try
		{
			var shipment = await dataService.GetShipmentAsync(trackingNumber);
			TrackingEntry.Text = string.Empty;
			await Navigation.PushAsync(new ShipmentDetailsPage(dataService, shipment));
		}
		catch (Exception exception)
		{
			ShowError(ApiError.From(exception));
		}
		finally
		{
			SetBusy(false);
		}
	}

	private async void OnCityApplied(object? sender, EventArgs e)
	{
		city = string.IsNullOrWhiteSpace(CityEntry.Text) ? null : CityEntry.Text.Trim();
		page = 1;
		await LoadAsync();
	}

	private async void OnClearClicked(object? sender, EventArgs e)
	{
		CityEntry.Text = string.Empty;
		city = null;
		status = null;
		page = 1;
		HighlightChip(string.Empty);
		await LoadAsync();
	}

	private async void OnStatusChipClicked(object? sender, EventArgs e)
	{
		var name = (sender as Button)?.CommandParameter as string ?? string.Empty;
		status = Enum.TryParse<ShipmentStatus>(name, out var parsed) ? parsed : null;
		page = 1;
		HighlightChip(name);
		await LoadAsync();
	}

	private async void OnPreviousClicked(object? sender, EventArgs e)
	{
		if (page <= 1)
			return;
		page--;
		await LoadAsync();
	}

	private async void OnNextClicked(object? sender, EventArgs e)
	{
		if (page >= totalPages)
			return;
		page++;
		await LoadAsync();
	}

	private async void OnRetryClicked(object? sender, EventArgs e) => await LoadAsync();

	private async void OnShipmentSelected(object? sender, SelectionChangedEventArgs e)
	{
		if (e.CurrentSelection.FirstOrDefault() is not ShipmentResponse shipment)
			return;

		ShipmentsView.SelectedItem = null;
		await Navigation.PushAsync(new ShipmentDetailsPage(dataService, shipment));
	}

	private async void OnNewShipmentClicked(object? sender, EventArgs e) =>
		await Navigation.PushAsync(new ShipmentEditPage(dataService, shipment: null));

	private void ShowError(ApiError error)
	{
		if (error.IsSessionExpired)
		{
			((App)Application.Current!).ShowSignIn(ApiError.SessionExpiredMessage);
			return;
		}
		MessageLabel.Text = error.Message;
		RetryButton.IsVisible = error.IsNetworkFailure;
	}

	// Purely visual: fills the selected chip with its status colour.
	private void HighlightChip(string selected)
	{
		foreach (var chip in StatusChips.Children.OfType<Button>())
		{
			if (Equals(chip.CommandParameter, selected))
			{
				chip.BackgroundColor = chip.BorderColor;
				chip.TextColor = Colors.White;
			}
			else
			{
				chip.ClearValue(BackgroundColorProperty);
				chip.ClearValue(Button.TextColorProperty);
			}
		}
	}

	private void SetBusy(bool busy) => BusyIndicator.IsRunning = BusyIndicator.IsVisible = busy;
}
