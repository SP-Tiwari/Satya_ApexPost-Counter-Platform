using System.Globalization;
using ApexPost.Branch.Data;
using ApexPost.Client;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

// Create / edit shipment screen. As the root of the "New Shipment" flyout item
// it creates a shipment; reached by route (shipment-edit?trackingNumber=...)
// it edits that shipment, which it reads from the API first; reached by route
// with newTrackingNumber (a scanned label with no shipment, UC1) it creates
// that shipment, with the tracking number pre-filled. Save is enabled
// only when the required fields are filled; the API remains the judge, and
// its 400 messages are shown next to the matching fields.
public sealed partial class ShipmentEditViewModel : ViewModelBase, IQueryAttributable
{
	private static readonly IReadOnlyDictionary<string, string> NoFieldErrors = new Dictionary<string, string>();

	private readonly IShipmentDataService dataService;

	// The shipment as the API returned it, once loaded (edit only).
	private ShipmentResponse? original;

	// Create mode reached by route (shipment-edit?newTrackingNumber=...) from
	// a scanned label, rather than as the New Shipment flyout page.
	private bool createdFromScan;

	public ShipmentEditViewModel(IShipmentDataService dataService)
	{
		this.dataService = dataService;
		TrackingNumber = RecipientName = RecipientPhone = RecipientAddress = RecipientCity = WeightText = string.Empty;
		FieldErrors = NoFieldErrors;
	}

	// Null when creating; the shipment's tracking number when editing.
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(IsEditing), nameof(Heading))]
	[NotifyCanExecuteChangedFor(nameof(SaveCommand), nameof(DeleteCommand))]
	public partial string? EditingTrackingNumber { get; private set; }

	public bool IsEditing => EditingTrackingNumber is not null;

	public string Heading => EditingTrackingNumber ?? "New shipment";

	// The status Picker's items, shown as words by EnumToTextConverter.
	public IReadOnlyList<ShipmentStatus> Statuses { get; } = Enum.GetValues<ShipmentStatus>();

	// The form fields: each change re-checks whether Save can run.
	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(SaveCommand))]
	public partial string TrackingNumber { get; set; }

	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(SaveCommand))]
	public partial string RecipientName { get; set; }

	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(SaveCommand))]
	public partial string RecipientPhone { get; set; }

	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(SaveCommand))]
	public partial string RecipientAddress { get; set; }

	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(SaveCommand))]
	public partial string RecipientCity { get; set; }

	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(SaveCommand))]
	public partial string WeightText { get; set; }

	[ObservableProperty]
	public partial ShipmentStatus? SelectedStatus { get; set; }

	// The API's validation messages from the last 400, keyed by field name.
	// Each *Error property below is computed from it, so they are announced
	// whenever it changes.
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(TrackingNumberError), nameof(RecipientNameError), nameof(RecipientPhoneError),
		nameof(RecipientAddressError), nameof(RecipientCityError), nameof(WeightError))]
	private partial IReadOnlyDictionary<string, string> FieldErrors { get; set; }

	public string? TrackingNumberError => FieldErrors.GetValueOrDefault("TrackingNumber");

	public string? RecipientNameError => FieldErrors.GetValueOrDefault("RecipientName");

	public string? RecipientPhoneError => FieldErrors.GetValueOrDefault("RecipientPhone");

	public string? RecipientAddressError => FieldErrors.GetValueOrDefault("RecipientAddress");

	public string? RecipientCityError => FieldErrors.GetValueOrDefault("RecipientCity");

	public string? WeightError => FieldErrors.GetValueOrDefault("WeightKg");

	public void ApplyQueryAttributes(IDictionary<string, object> query)
	{
		if (query.TryGetValue(Routes.TrackingNumber, out var value) && value is string trackingNumber)
			EditingTrackingNumber = trackingNumber;

		if (query.TryGetValue(Routes.NewTrackingNumber, out var scanned) && scanned is string newTrackingNumber)
		{
			TrackingNumber = newTrackingNumber;
			createdFromScan = true;
		}
	}

	protected override void OnBusyChanged()
	{
		SaveCommand.NotifyCanExecuteChanged();
		DeleteCommand.NotifyCanExecuteChanged();
		CancelCommand.NotifyCanExecuteChanged();
	}

	// Run when the page appears. Edit only: GET /api/v2/shipments/{trackingNumber}
	// fills the form, once (returning to the page keeps what was typed).
	[RelayCommand]
	private async Task LoadAsync()
	{
		if (EditingTrackingNumber is not { } trackingNumber || original is not null)
			return;

		ShipmentResponse? loaded = null;
		if (await RunAsync(async () => loaded = await dataService.GetShipmentAsync(trackingNumber)) && loaded is not null)
		{
			original = loaded;
			Fill(loaded);
			SaveCommand.NotifyCanExecuteChanged();
			DeleteCommand.NotifyCanExecuteChanged();
		}
	}

	private bool CanSave() =>
		!IsBusy
		&& (IsEditing ? original is not null : !string.IsNullOrWhiteSpace(TrackingNumber))
		&& !string.IsNullOrWhiteSpace(RecipientName)
		&& !string.IsNullOrWhiteSpace(RecipientPhone)
		&& !string.IsNullOrWhiteSpace(RecipientAddress)
		&& !string.IsNullOrWhiteSpace(RecipientCity)
		&& !string.IsNullOrWhiteSpace(WeightText);

	// Concurrent executions are refused (the Toolkit default, stated here):
	// a double tap cannot create two shipments.
	[RelayCommand(CanExecute = nameof(CanSave), AllowConcurrentExecutions = false)]
	private async Task SaveAsync()
	{
		FieldErrors = NoFieldErrors;
		if (original is null)
		{
			// POST /api/v2/shipments. From the flyout: back to the list, which
			// reloads. From a scanned label: this page is replaced by the new
			// shipment's details (relative route "../shipment-details?...").
			var newTrackingNumber = Clean(TrackingNumber);
			if (await RunAsync(() => dataService.CreateShipmentAsync(new CreateShipmentRequest
			{
				TrackingNumber = newTrackingNumber,
				RecipientName = Clean(RecipientName),
				RecipientPhone = Clean(RecipientPhone),
				RecipientAddress = Clean(RecipientAddress),
				RecipientCity = Clean(RecipientCity),
				WeightKg = ParseWeight()
			}), ShowFieldErrors))
			{
				Clear();
				await Shell.Current.GoToAsync(createdFromScan
					? $"../{Routes.ShipmentDetailsFor(newTrackingNumber)}"
					: "//shipments");
			}
			return;
		}

		// PUT /api/v2/shipments/{trackingNumber}, then the status change if
		// the status was changed.
		var shipment = original;
		var saved = await RunAsync(() => dataService.UpdateShipmentAsync(shipment.TrackingNumber, new UpdateShipmentRequest
		{
			RecipientName = Clean(RecipientName),
			RecipientPhone = Clean(RecipientPhone),
			RecipientAddress = Clean(RecipientAddress),
			RecipientCity = Clean(RecipientCity),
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

		// Back (relative route "..") to the details page, which reads the
		// shipment again.
		await Shell.Current.GoToAsync("..");
	}

	private bool CanDelete() => !IsBusy && original is not null;

	// DELETE /api/v2/shipments/{trackingNumber} after a confirmation, then two
	// pages back (relative route "../.."): past the details page to the list,
	// which reloads.
	[RelayCommand(CanExecute = nameof(CanDelete), AllowConcurrentExecutions = false)]
	private async Task DeleteAsync()
	{
		if (original is not { } shipment)
			return;

		var confirmed = await Shell.Current.DisplayAlertAsync(
			"Delete shipment",
			$"Delete shipment {shipment.TrackingNumber}? This cannot be undone.",
			"Delete",
			"Keep");
		if (confirmed && await RunAsync(() => dataService.DeleteShipmentAsync(shipment.TrackingNumber)))
			await Shell.Current.GoToAsync("../..");
	}

	private bool CanCancel() => !IsBusy;

	[RelayCommand(CanExecute = nameof(CanCancel))]
	private async Task CancelAsync()
	{
		if (IsEditing || createdFromScan)
		{
			await Shell.Current.GoToAsync("..");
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
		FieldErrors = NoFieldErrors;
	}

	private void ShowFieldErrors(ApiError error) => FieldErrors = error.FieldErrors;

	// An Entry can hand back null; the request gets a trimmed, non-null text.
	private static string Clean(string? text) => text?.Trim() ?? string.Empty;

	// A weight that is not a number is sent as missing, and the API answers
	// with its own validation message for the field.
	private decimal? ParseWeight() =>
		decimal.TryParse(WeightText, NumberStyles.Number, CultureInfo.CurrentCulture, out var weight)
		|| decimal.TryParse(WeightText, NumberStyles.Number, CultureInfo.InvariantCulture, out weight)
			? weight
			: null;
}
