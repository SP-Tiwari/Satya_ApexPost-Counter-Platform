using ApexPost.Branch.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

// Counter intake (UC2), opened from the details page by route:
// intake?trackingNumber=APX-12345678. Staff photograph the parcel, choose its
// condition, add notes if needed, and mark where it was received; the record
// and photo stay on the device (IntakeStore) and appear on the details page.
//
// Platforms (decision D8): Android takes the photo with the camera and the
// location with GPS. On Windows the photo is chosen from an image file, and
// the location is reported as not available; the intake can still be saved.
public sealed partial class IntakeViewModel : ViewModelBase, IQueryAttributable
{
	// Placeholders until the owner's own measurements on the phone decide
	// them (D2 photo size); see WEEK9-DESIGN.md. The GPS settings (D3) are in
	// LocationFix.
	private const int PhotoMaxDimension = 1600;
	private const int PhotoQuality = 80;

	private readonly IntakeStore store;
	private readonly StaffSession session;
	private bool saved;

	public IntakeViewModel(IntakeStore store, StaffSession session)
	{
		this.store = store;
		this.session = session;
		TrackingNumber = Notes = LocationText = string.Empty;
		LabelCheckText = "Scan the parcel's label to check that it is this shipment.";
		Condition = ParcelCondition.Good;
		IsAndroid = DeviceInfo.Platform == DevicePlatform.Android;
	}

	// Camera and GPS (Android) or file and no location (Windows, D8).
	public bool IsAndroid { get; }

	public string PhotoButtonText => (IsAndroid, HasPhoto) switch
	{
		(true, false) => "Take photo",
		(true, true) => "Retake photo",
		(false, false) => "Choose photo file",
		(false, true) => "Choose another file"
	};

	[ObservableProperty]
	public partial string TrackingNumber { get; private set; }

	// The saved photo file, shown by PhotoPathToImageConverter.
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(HasPhoto), nameof(PhotoButtonText))]
	[NotifyCanExecuteChangedFor(nameof(RemovePhotoCommand))]
	public partial string? PhotoPath { get; private set; }

	public bool HasPhoto => PhotoPath is not null;

	// Two-way bound to the condition choice and the notes.
	[ObservableProperty]
	public partial ParcelCondition Condition { get; set; }

	[ObservableProperty]
	public partial string Notes { get; set; }

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(HasLocation))]
	public partial Location? Location { get; private set; }

	public bool HasLocation => Location is not null;

	// The coordinates, accuracy and time of the fix, or why there is none.
	[ObservableProperty]
	public partial string LocationText { get; private set; }

	// A permission was refused: the notice with Open settings is shown.
	[ObservableProperty]
	public partial string? PermissionMessage { get; private set; }

	// The result of the label check (scanner?purpose=intake), or the hint.
	[ObservableProperty]
	public partial string LabelCheckText { get; private set; }

	// True when the scanned label is a different shipment.
	[ObservableProperty]
	public partial bool LabelMismatch { get; private set; }

	// Set while the scanner is open on top of this page, so that the page
	// disappearing does not count as leaving the intake (Leave).
	private bool checkingLabel;

	// Two ways in: from the details page with the tracking number, and back
	// from the scanner with the label it read (scannedValue). The second must
	// not reset the page.
	public void ApplyQueryAttributes(IDictionary<string, object> query)
	{
		if (query.TryGetValue(Routes.TrackingNumber, out var value) && value is string trackingNumber)
		{
			TrackingNumber = trackingNumber;
			LocationText = IsAndroid
				? "Not marked yet."
				: "Location is not available on this device. The intake can be saved without a location.";
		}

		if (query.TryGetValue(Routes.ScannedValue, out var scanned) && scanned is string label)
		{
			LabelMismatch = !string.Equals(label, TrackingNumber, StringComparison.OrdinalIgnoreCase);
			LabelCheckText = LabelMismatch
				? $"The label reads {label}, not {TrackingNumber}. Check that this is the right parcel."
				: $"Label checked: {label} matches this shipment.";
		}
	}

	// Opens the one scanner page (scanner?purpose=intake); it returns the
	// label it read with GoToAsync("..", parameters).
	[RelayCommand(CanExecute = nameof(IsIdle))]
	private async Task CheckLabelAsync()
	{
		checkingLabel = true;
		try
		{
			await Shell.Current.GoToAsync(Routes.ScanForIntake);
		}
		catch
		{
			checkingLabel = false;
			throw;
		}
	}

	protected override void OnBusyChanged()
	{
		CheckLabelCommand.NotifyCanExecuteChanged();
		TakePhotoCommand.NotifyCanExecuteChanged();
		MarkReceivedHereCommand.NotifyCanExecuteChanged();
		SaveCommand.NotifyCanExecuteChanged();
	}

	private bool IsIdle() => !IsBusy;

	// Take (or retake) the photo. The new file replaces the old one, which is
	// deleted.
	[RelayCommand(CanExecute = nameof(IsIdle))]
	private async Task TakePhotoAsync()
	{
		PermissionMessage = null;
		if (IsAndroid && await DevicePermissions.RequestAsync<Permissions.Camera>() is var outcome && outcome != PermissionOutcome.Granted)
		{
			PermissionMessage = outcome == PermissionOutcome.Denied
				? "Camera access was refused. Allow it to photograph the parcel, or save the intake without a photo."
				: "Camera access is turned off for ApexPost Branch. Open settings to allow it.";
			return;
		}

		await RunAsync(async () =>
		{
			var options = new MediaPickerOptions
			{
				Title = $"Parcel {TrackingNumber}",
				MaximumWidth = PhotoMaxDimension,
				MaximumHeight = PhotoMaxDimension,
				CompressionQuality = PhotoQuality
			};
			var photo = IsAndroid
				? await MediaPicker.Default.CapturePhotoAsync(options)
				: (await MediaPicker.Default.PickPhotosAsync(options)).FirstOrDefault();
			if (photo is null)
				return;

			Directory.CreateDirectory(IntakeStore.PhotoFolder);
			var path = Path.Combine(IntakeStore.PhotoFolder, $"{TrackingNumber}-{DateTime.Now:yyyyMMdd-HHmmss}{Path.GetExtension(photo.FileName)}");
			await using (var source = await photo.OpenReadAsync())
			await using (var target = File.Create(path))
				await source.CopyToAsync(target);

			// On Android the camera's file is a temporary copy in the app's cache.
			// On Windows it can be the user's own picture, so it is kept.
			if (IsAndroid)
				File.Delete(photo.FullPath);

			DeletePhotoFile();
			PhotoPath = path;
		});
	}

	[RelayCommand(CanExecute = nameof(HasPhoto))]
	private void RemovePhoto()
	{
		DeletePhotoFile();
		PhotoPath = null;
	}

	// "Mark received here": one GPS fix with a timeout (Android). On Windows
	// the button is not shown (D8).
	[RelayCommand(CanExecute = nameof(IsIdle))]
	private async Task MarkReceivedHereAsync()
	{
		PermissionMessage = null;
		var outcome = await DevicePermissions.RequestAsync<Permissions.LocationWhenInUse>();
		if (outcome != PermissionOutcome.Granted)
		{
			PermissionMessage = outcome == PermissionOutcome.Denied
				? "Location access was refused. Allow it to record where the parcel was received, or save without a location."
				: "Location access is turned off for ApexPost Branch. Open settings to allow it.";
			return;
		}

		// Cleared first: MAUI treats two positions with the same coordinates as
		// equal, so without this a second fix would keep the first one's time.
		Location = null;
		LocationText = $"Getting a location fix (up to {LocationFix.Timeout.TotalSeconds:0} seconds)…";
		Location? fix = null;
		await RunAsync(async () => fix = await LocationFix.GetAsync());
		Location = fix;
		LocationText = fix is null
			? $"{LocationFix.NoFixMessage} Try again, or save without a location."
			: "Received here:";
	}

	[RelayCommand]
	private static void OpenSettings() => DevicePermissions.OpenSettings();

	// The record stays on the device; then back to the details page, which
	// shows it.
	[RelayCommand(CanExecute = nameof(IsIdle))]
	private async Task SaveAsync()
	{
		var record = new IntakeRecord
		{
			Id = Guid.NewGuid(),
			TrackingNumber = TrackingNumber,
			StaffId = session.Current.StaffId,
			ReceivedAt = DateTime.Now,
			Condition = Condition,
			Notes = string.IsNullOrWhiteSpace(Notes) ? null : Notes.Trim(),
			PhotoPath = PhotoPath,
			Latitude = Location?.Latitude,
			Longitude = Location?.Longitude,
			AccuracyMetres = Location?.Accuracy,
			LocationTime = Location?.Timestamp
		};
		if (await RunAsync(() => store.AddAsync(record)))
		{
			saved = true;
			await Shell.Current.GoToAsync("..");
		}
	}

	// Leaving without saving deletes the photo that was taken for it.
	[RelayCommand]
	private async Task CancelAsync()
	{
		DeletePhotoFile();
		PhotoPath = null;
		await Shell.Current.GoToAsync("..");
	}

	// Run when the page disappears: an unsaved photo is not kept. Opening the
	// scanner for the label check is not leaving: the page comes back.
	[RelayCommand]
	private void Leave()
	{
		if (checkingLabel)
		{
			checkingLabel = false;
			return;
		}

		if (!saved)
		{
			DeletePhotoFile();
			PhotoPath = null;
		}
	}

	private void DeletePhotoFile()
	{
		if (PhotoPath is not null && File.Exists(PhotoPath))
			File.Delete(PhotoPath);
	}
}
