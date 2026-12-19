using System.Globalization;
using ApexPost.Branch.Data;
using ApexPost.Branch.Mvvm;
using ApexPost.Client;

namespace ApexPost.Branch.ViewModels;

// Create / edit shipment screen. With no shipment it creates one (the root of
// the "New Shipment" flyout item); with a shipment it edits it (pushed from
// the details page). Save is enabled only when the required fields are
// filled; the API remains the judge, and its 400 messages are shown next to
// the matching fields.
public sealed class ShipmentEditViewModel : ViewModelBase
{
	private readonly IShipmentDataService dataService;
	private readonly ShipmentResponse? shipment;
	private string trackingNumber = string.Empty;
	private string recipientName = string.Empty;
	private string recipientPhone = string.Empty;
	private string recipientAddress = string.Empty;
	private string recipientCity = string.Empty;
	private string weightText = string.Empty;
	private ShipmentStatus? selectedStatus;
	private IReadOnlyDictionary<string, string> fieldErrors = new Dictionary<string, string>();

	public ShipmentEditViewModel(IShipmentDataService dataService, ShipmentResponse? shipment)
	{
		this.dataService = dataService;
		this.shipment = shipment;
		SaveCommand = new AsyncRelayCommand(SaveAsync, CanSave);
		DeleteCommand = new AsyncRelayCommand(DeleteAsync, () => !IsBusy && IsEditing);
		CancelCommand = new AsyncRelayCommand(CancelAsync, () => !IsBusy);
		if (shipment is not null)
			Fill(shipment);
	}

	public bool IsEditing => shipment is not null;

	public bool IsCreating => shipment is null;

	public string Heading => shipment?.TrackingNumber ?? "New shipment";

	// The status Picker's items, shown as words by EnumToTextConverter.
	public IReadOnlyList<ShipmentStatus> Statuses { get; } = Enum.GetValues<ShipmentStatus>();

	public string TrackingNumber { get => trackingNumber; set => SetField(ref trackingNumber, value); }

	public string RecipientName { get => recipientName; set => SetField(ref recipientName, value); }

	public string RecipientPhone { get => recipientPhone; set => SetField(ref recipientPhone, value); }

	public string RecipientAddress { get => recipientAddress; set => SetField(ref recipientAddress, value); }

	public string RecipientCity { get => recipientCity; set => SetField(ref recipientCity, value); }

	public string WeightText { get => weightText; set => SetField(ref weightText, value); }

	public ShipmentStatus? SelectedStatus { get => selectedStatus; set => SetProperty(ref selectedStatus, value); }

	// The API's validation message for each field, or null.
	public string? TrackingNumberError => fieldErrors.GetValueOrDefault("TrackingNumber");

	public string? RecipientNameError => fieldErrors.GetValueOrDefault("RecipientName");

	public string? RecipientPhoneError => fieldErrors.GetValueOrDefault("RecipientPhone");

	public string? RecipientAddressError => fieldErrors.GetValueOrDefault("RecipientAddress");

	public string? RecipientCityError => fieldErrors.GetValueOrDefault("RecipientCity");

	public string? WeightError => fieldErrors.GetValueOrDefault("WeightKg");

	public AsyncRelayCommand SaveCommand { get; }

	public AsyncRelayCommand DeleteCommand { get; }

	public AsyncRelayCommand CancelCommand { get; }

	protected override void OnBusyChanged()
	{
		SaveCommand.RaiseCanExecuteChanged();
		DeleteCommand.RaiseCanExecuteChanged();
		CancelCommand.RaiseCanExecuteChanged();
	}

	private bool CanSave() =>
		!IsBusy
		&& (IsEditing || !string.IsNullOrWhiteSpace(TrackingNumber))
		&& !string.IsNullOrWhiteSpace(RecipientName)
		&& !string.IsNullOrWhiteSpace(RecipientPhone)
		&& !string.IsNullOrWhiteSpace(RecipientAddress)
		&& !string.IsNullOrWhiteSpace(RecipientCity)
		&& !string.IsNullOrWhiteSpace(WeightText);

	private async Task SaveAsync()
	{
		ShowFieldErrors(new Dictionary<string, string>());
		if (shipment is null)
		{
			// POST /api/v2/shipments, then back to the list, which reloads.
			if (await RunAsync(() => dataService.CreateShipmentAsync(new CreateShipmentRequest
			{
				TrackingNumber = TrackingNumber.Trim(),
				RecipientName = RecipientName.Trim(),
				RecipientPhone = RecipientPhone.Trim(),
				RecipientAddress = RecipientAddress.Trim(),
				RecipientCity = RecipientCity.Trim(),
				WeightKg = ParseWeight()
			}), ShowFieldErrors))
			{
				Clear();
				await Shell.Current.GoToAsync("//shipments");
			}
			return;
		}

		// PUT /api/v2/shipments/{trackingNumber}, then the status change if
		// the status was changed.
		var saved = await RunAsync(() => dataService.UpdateShipmentAsync(shipment.TrackingNumber, new UpdateShipmentRequest
		{
			RecipientName = RecipientName.Trim(),
			RecipientPhone = RecipientPhone.Trim(),
			RecipientAddress = RecipientAddress.Trim(),
			RecipientCity = RecipientCity.Trim(),
			WeightKg = ParseWeight()
		}), ShowFieldErrors);
		if (!saved)
			return;

		if (SelectedStatus is { } newStatus && newStatus != shipment.Status
			&& !await RunAsync(() => dataService.ChangeStatusAsync(shipment.TrackingNumber, newStatus)))
		{
			// The details were saved; the status endpoint (Courier role only)
			// refused. The refusal is shown without losing the save.
			ErrorMessage = $"The details were saved. The status was not changed: {ErrorMessage}";
			SelectedStatus = shipment.Status;
			return;
		}

		// Back to the details page, which reads the shipment again.
		await Shell.Current.Navigation.PopAsync();
	}

	// DELETE /api/v2/shipments/{trackingNumber} after a confirmation, then
	// back to the root of the Shipments stack: the list, which reloads.
	private async Task DeleteAsync()
	{
		if (shipment is null)
			return;

		var confirmed = await Shell.Current.DisplayAlertAsync(
			"Delete shipment",
			$"Delete shipment {shipment.TrackingNumber}? This cannot be undone.",
			"Delete",
			"Keep");
		if (confirmed && await RunAsync(() => dataService.DeleteShipmentAsync(shipment.TrackingNumber)))
			await Shell.Current.Navigation.PopToRootAsync();
	}

	private async Task CancelAsync()
	{
		if (IsEditing)
		{
			await Shell.Current.Navigation.PopAsync();
			return;
		}
		Clear();
		await Shell.Current.GoToAsync("//shipments");
	}

	private void Fill(ShipmentResponse source)
	{
		RecipientName = source.Recipient.Name;
		RecipientPhone = source.Recipient.Phone;
		RecipientAddress = source.Recipient.Address;
		RecipientCity = source.Recipient.City;
		WeightText = source.WeightKg.ToString("0.00", CultureInfo.CurrentCulture);
		SelectedStatus = source.Status;
	}

	// The New Shipment page stays open in the flyout, so after a save or a
	// cancel it is emptied for the next shipment.
	private void Clear()
	{
		TrackingNumber = RecipientName = RecipientPhone = RecipientAddress = RecipientCity = WeightText = string.Empty;
		ErrorMessage = null;
		ShowFieldErrors(new Dictionary<string, string>());
	}

	private void ShowFieldErrors(ApiError error) => ShowFieldErrors(error.FieldErrors);

	private void ShowFieldErrors(IReadOnlyDictionary<string, string> errors)
	{
		fieldErrors = errors;
		OnPropertyChanged(nameof(TrackingNumberError));
		OnPropertyChanged(nameof(RecipientNameError));
		OnPropertyChanged(nameof(RecipientPhoneError));
		OnPropertyChanged(nameof(RecipientAddressError));
		OnPropertyChanged(nameof(RecipientCityError));
		OnPropertyChanged(nameof(WeightError));
	}

	// A form field: when it changes, Save is enabled or disabled again.
	private void SetField(ref string field, string value, [System.Runtime.CompilerServices.CallerMemberName] string? propertyName = null)
	{
		if (SetProperty(ref field, value ?? string.Empty, propertyName))
			SaveCommand.RaiseCanExecuteChanged();
	}

	// A weight that is not a number is sent as missing, and the API answers
	// with its own validation message for the field.
	private decimal? ParseWeight() =>
		decimal.TryParse(WeightText, NumberStyles.Number, CultureInfo.CurrentCulture, out var weight)
		|| decimal.TryParse(WeightText, NumberStyles.Number, CultureInfo.InvariantCulture, out weight)
			? weight
			: null;
}
