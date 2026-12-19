using System.Globalization;
using ApexPost.Branch.Data;
using ApexPost.Client;

namespace ApexPost.Branch.Views;

// Week 7: the page's behaviour is in code-behind for now; Milestone 3 moves it
// into ShipmentEditViewModel. One page serves both create (shipment is null)
// and edit (the shipment to change is passed through the constructor).
public partial class ShipmentEditPage : ContentPage
{
	private readonly IShipmentDataService dataService;
	private readonly ShipmentResponse? shipment;
	private bool busy;

	public ShipmentEditPage(IShipmentDataService dataService, ShipmentResponse? shipment)
	{
		InitializeComponent();
		this.dataService = dataService;
		this.shipment = shipment;

		var creating = shipment is null;
		Title = creating ? "New shipment" : "Edit shipment";
		HeadingLabel.Text = creating ? "New shipment" : shipment!.TrackingNumber;
		TrackingField.IsVisible = creating;
		StatusField.IsVisible = !creating;
		DeleteButton.IsVisible = !creating;
		StatusPicker.ItemsSource = Enum.GetValues<ShipmentStatus>();

		if (shipment is not null)
		{
			NameEntry.Text = shipment.Recipient.Name;
			PhoneEntry.Text = shipment.Recipient.Phone;
			AddressEntry.Text = shipment.Recipient.Address;
			CityEntry.Text = shipment.Recipient.City;
			WeightEntry.Text = shipment.WeightKg.ToString("0.00", CultureInfo.CurrentCulture);
			StatusPicker.SelectedItem = shipment.Status;
		}
		SaveButton.IsEnabled = CanSave();
	}

	// Save is enabled only when the required fields are filled. The API stays
	// the judge of the formats and ranges.
	private void OnFieldChanged(object? sender, TextChangedEventArgs e) => SaveButton.IsEnabled = CanSave();

	private async void OnSaveClicked(object? sender, EventArgs e)
	{
		if (!CanSave() || busy)
			return;

		SetBusy(true);
		ClearErrors();
		try
		{
			if (shipment is null)
			{
				await dataService.CreateShipmentAsync(new CreateShipmentRequest
				{
					TrackingNumber = TrackingEntry.Text?.Trim(),
					RecipientName = NameEntry.Text?.Trim(),
					RecipientPhone = PhoneEntry.Text?.Trim(),
					RecipientAddress = AddressEntry.Text?.Trim(),
					RecipientCity = CityEntry.Text?.Trim(),
					WeightKg = ParseWeight()
				});
			}
			else
			{
				await dataService.UpdateShipmentAsync(shipment.TrackingNumber, new UpdateShipmentRequest
				{
					RecipientName = NameEntry.Text?.Trim(),
					RecipientPhone = PhoneEntry.Text?.Trim(),
					RecipientAddress = AddressEntry.Text?.Trim(),
					RecipientCity = CityEntry.Text?.Trim(),
					WeightKg = ParseWeight()
				});
				if (StatusPicker.SelectedItem is ShipmentStatus newStatus && newStatus != shipment.Status)
					await ChangeStatusAsync(newStatus);
			}
			if (!MessageLabel.IsVisible)
				await Navigation.PopAsync();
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

	// The details were saved; the status is a separate API call, so its
	// refusal (403 for every staff member) is shown without losing the save.
	private async Task ChangeStatusAsync(ShipmentStatus newStatus)
	{
		try
		{
			await dataService.ChangeStatusAsync(shipment!.TrackingNumber, newStatus);
		}
		catch (Exception exception)
		{
			var error = ApiError.From(exception);
			if (error.IsSessionExpired)
				throw;
			StatusPicker.SelectedItem = shipment!.Status;
			MessageLabel.Text = $"The details were saved. The status was not changed: {error.Message}";
			MessageLabel.IsVisible = true;
		}
	}

	private async void OnDeleteClicked(object? sender, EventArgs e)
	{
		if (shipment is null || busy)
			return;

		var confirmed = await DisplayAlertAsync(
			"Delete shipment",
			$"Delete shipment {shipment.TrackingNumber}? This cannot be undone.",
			"Delete",
			"Keep");
		if (!confirmed)
			return;

		SetBusy(true);
		ClearErrors();
		try
		{
			await dataService.DeleteShipmentAsync(shipment.TrackingNumber);
			// The details page of a deleted shipment has nothing to show, so
			// it is removed and the app returns to the page before it.
			var stack = Navigation.NavigationStack;
			if (stack.Count >= 2 && stack[^2] is ShipmentDetailsPage details)
				Navigation.RemovePage(details);
			await Navigation.PopAsync();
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

	private async void OnCancelClicked(object? sender, EventArgs e) => await Navigation.PopAsync();

	private void ShowError(ApiError error)
	{
		if (error.IsSessionExpired)
		{
			((App)Application.Current!).ShowSignIn(ApiError.SessionExpiredMessage);
			return;
		}
		ShowFieldError(TrackingError, error.FieldError("TrackingNumber"));
		ShowFieldError(NameError, error.FieldError("RecipientName"));
		ShowFieldError(PhoneError, error.FieldError("RecipientPhone"));
		ShowFieldError(AddressError, error.FieldError("RecipientAddress"));
		ShowFieldError(CityError, error.FieldError("RecipientCity"));
		ShowFieldError(WeightError, error.FieldError("WeightKg"));
		MessageLabel.Text = error.Message;
		MessageLabel.IsVisible = true;
	}

	private static void ShowFieldError(Label label, string? message)
	{
		label.Text = message;
		label.IsVisible = !string.IsNullOrEmpty(message);
	}

	private void ClearErrors()
	{
		foreach (var label in new[] { TrackingError, NameError, PhoneError, AddressError, CityError, WeightError, MessageLabel })
			label.IsVisible = false;
	}

	private bool CanSave() =>
		(shipment is not null || !string.IsNullOrWhiteSpace(TrackingEntry.Text))
		&& !string.IsNullOrWhiteSpace(NameEntry.Text)
		&& !string.IsNullOrWhiteSpace(PhoneEntry.Text)
		&& !string.IsNullOrWhiteSpace(AddressEntry.Text)
		&& !string.IsNullOrWhiteSpace(CityEntry.Text)
		&& !string.IsNullOrWhiteSpace(WeightEntry.Text);

	// A weight that is not a number is sent as missing, and the API answers
	// with its own validation message for the field.
	private decimal? ParseWeight() =>
		decimal.TryParse(WeightEntry.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out var weight)
		|| decimal.TryParse(WeightEntry.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out weight)
			? weight
			: null;

	private void SetBusy(bool value)
	{
		busy = value;
		BusyIndicator.IsRunning = BusyIndicator.IsVisible = value;
		SaveButton.IsEnabled = !value && CanSave();
		DeleteButton.IsEnabled = !value;
	}
}
