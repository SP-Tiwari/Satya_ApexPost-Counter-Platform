using ApexPost.Branch.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

// What the last scan did, shown as a colour flash on the scanner frame (and a
// vibration on Android).
public enum ScanFeedback
{
	None,
	Accepted,
	Rejected
}

// The state behind the scan panel (Controls/ScanPanel), shared by the two
// screens that scan: the find scanner (UC1) and the dispatch bag (UC3). It
// owns the camera state, camera access, the torch, manual entry and the
// feedback flash. Each tracking number it reads, from the camera or typed,
// goes to the screen's handler, which decides what it means and answers with
// Accept or Reject.
//
// The camera (ZXing.Net.Maui, decision D1) is used on Android only. On
// Windows the panel says so and offers manual entry (decision D8).
public sealed partial class ScanSession : ObservableObject
{
	private static readonly TimeSpan FeedbackDuration = TimeSpan.FromMilliseconds(700);

	// The camera reports a label again and again while it stays in view; the
	// same value is handled once until a different one is read or this time
	// has passed.
	private static readonly TimeSpan RepeatWindow = TimeSpan.FromSeconds(3);

	private readonly Func<string, Task> handleScan;
	private string readyText = string.Empty;
	private string? lastValue;
	private DateTime lastValueTime;

	public ScanSession(Func<string, Task> handleScan)
	{
		this.handleScan = handleScan;
		ManualEntry = string.Empty;
		StatusText = string.Empty;
		IsCameraSupported = DeviceInfo.Platform == DevicePlatform.Android && ZXing.Net.Maui.BarcodeScanning.IsSupported;
	}

	// Android with a camera. False on Windows (decision D8: manual entry).
	public bool IsCameraSupported { get; }

	// Camera access granted: the preview is shown.
	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(ToggleTorchCommand))]
	public partial bool IsCameraReady { get; private set; }

	// Bound to the camera view: frames are decoded only while this is true.
	[ObservableProperty]
	public partial bool IsDetecting { get; private set; }

	[ObservableProperty]
	public partial bool IsTorchOn { get; set; }

	// What the scanner is doing, why the camera is not in use, or the result
	// of the last scan.
	[ObservableProperty]
	public partial string StatusText { get; set; }

	[ObservableProperty]
	public partial ScanFeedback Feedback { get; private set; }

	// Camera access was refused: the permission notice is shown. When refused
	// permanently, only Open settings is offered.
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(CanAskAgain))]
	public partial PermissionOutcome? Refusal { get; private set; }

	public bool CanAskAgain => Refusal == PermissionOutcome.Denied;

	// Two-way bound to the manual entry field.
	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(UseManualEntryCommand))]
	public partial string ManualEntry { get; set; }

	// Run when the screen appears: on Android, ask for camera access now (the
	// moment it is needed) and start decoding; on Windows, explain the
	// fallback. readyText is what the screen asks staff to do.
	public async Task StartAsync(string readyText)
	{
		this.readyText = readyText;
		if (!IsCameraSupported)
		{
			StatusText = "Camera scanning is not available on this device. Enter the tracking number below.";
			return;
		}

		var outcome = await DevicePermissions.RequestAsync<Permissions.Camera>();
		IsCameraReady = outcome == PermissionOutcome.Granted;
		Refusal = IsCameraReady ? null : outcome;
		IsDetecting = IsCameraReady;
		StatusText = outcome switch
		{
			PermissionOutcome.Granted => readyText,
			PermissionOutcome.Denied => "Camera access was refused. Allow it to scan labels, or enter the number below.",
			_ => "Camera access is turned off for ApexPost Branch. Open settings to allow it, or enter the number below."
		};
	}

	// Run when the screen disappears: decoding stops and the torch goes off.
	public void Stop()
	{
		IsDetecting = false;
		IsTorchOn = false;
	}

	// The screen has finished with the scanner (find mode, after a result).
	public void Pause() => IsDetecting = false;

	public Task AcceptAsync(string message) => ShowFeedbackAsync(ScanFeedback.Accepted, message);

	public Task RejectAsync(string message) => ShowFeedbackAsync(ScanFeedback.Rejected, message);

	[RelayCommand]
	private Task RetryPermissionAsync() => StartAsync(readyText);

	[RelayCommand(CanExecute = nameof(IsCameraReady))]
	private void ToggleTorch() => IsTorchOn = !IsTorchOn;

	[RelayCommand]
	private static void OpenSettings() => DevicePermissions.OpenSettings();

	// The camera view's decoded values (on the main thread). The first value
	// in the ApexPost format goes to the screen; anything else is rejected and
	// scanning continues.
	[RelayCommand]
	private async Task DetectedAsync(IReadOnlyList<string>? values)
	{
		if (!IsDetecting || values is null || values.Count == 0)
			return;

		var trackingNumber = values.Select(TrackingNumbers.Normalize).FirstOrDefault(TrackingNumbers.IsValid);
		var value = trackingNumber ?? values[0];
		if (value == lastValue && DateTime.UtcNow - lastValueTime < RepeatWindow)
			return;
		lastValue = value;
		lastValueTime = DateTime.UtcNow;

		if (trackingNumber is null)
		{
			await RejectAsync($"Not an ApexPost label: {values[0]}");
			return;
		}
		await handleScan(trackingNumber);
	}

	private bool CanUseManualEntry() => TrackingNumbers.IsValid(TrackingNumbers.Normalize(ManualEntry));

	[RelayCommand(CanExecute = nameof(CanUseManualEntry))]
	private async Task UseManualEntryAsync()
	{
		var trackingNumber = TrackingNumbers.Normalize(ManualEntry);
		ManualEntry = string.Empty;
		await handleScan(trackingNumber);
	}

	// A colour flash on the frame, and on Android a short vibration (a long
	// one for a rejection).
	private async Task ShowFeedbackAsync(ScanFeedback feedback, string message)
	{
		StatusText = message;
		Feedback = feedback;
		if (DeviceInfo.Platform == DevicePlatform.Android && Vibration.Default.IsSupported)
			Vibration.Default.Vibrate(TimeSpan.FromMilliseconds(feedback == ScanFeedback.Accepted ? 80 : 400));
		await Task.Delay(FeedbackDuration);
		Feedback = ScanFeedback.None;
	}
}
