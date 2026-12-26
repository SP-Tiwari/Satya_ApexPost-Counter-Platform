using ApexPost.Branch.ViewModels;
#if ANDROID
using ZXing.Net.Maui;
using ZXing.Net.Maui.Controls;
#endif

namespace ApexPost.Branch.Controls;

public partial class ScanPanel : ContentView
{
	// The manual entry button's text: "Use this number" (find) or "Add to bag".
	public static readonly BindableProperty EntryButtonTextProperty =
		BindableProperty.Create(nameof(EntryButtonText), typeof(string), typeof(ScanPanel), "Use this number");

	// The camera area's height: shorter on the dispatch bag, which also shows
	// the bag list.
	public static readonly BindableProperty CameraHeightProperty =
		BindableProperty.Create(nameof(CameraHeight), typeof(double), typeof(ScanPanel), 340d);

	public ScanPanel()
	{
		InitializeComponent();
#if ANDROID
		AddCameraPreview();
#endif
	}

	public string EntryButtonText
	{
		get => (string)GetValue(EntryButtonTextProperty);
		set => SetValue(EntryButtonTextProperty, value);
	}

	public double CameraHeight
	{
		get => (double)GetValue(CameraHeightProperty);
		set => SetValue(CameraHeightProperty, value);
	}

#if ANDROID
	// The camera preview exists on Android only (decision D8), so it is
	// created here rather than in XAML, which every platform would load. It
	// goes under the overlay frame (index 0 of the camera area) and takes the
	// panel's ScanSession: decoding and the torch follow it, and what the
	// camera reads goes to its DetectedCommand.
	private void AddCameraPreview()
	{
		var camera = new CameraBarcodeReaderView
		{
			Options = new BarcodeReaderOptions
			{
				// The two formats of an ApexPost label (UC4).
				Formats = BarcodeFormat.QrCode | BarcodeFormat.Code128,
				AutoRotate = true,
				Multiple = false
			}
		};
		camera.SetBinding(CameraBarcodeReaderView.IsDetectingProperty, static (ScanSession session) => session.IsDetecting);
		camera.SetBinding(CameraBarcodeReaderView.IsTorchOnProperty, static (ScanSession session) => session.IsTorchOn);

		// The camera raises BarcodesDetected on a background thread; the
		// command runs on the main thread, where it may change bound values.
		camera.BarcodesDetected += (_, e) =>
		{
			var values = e.Results.Select(result => result.Value).ToArray();
			MainThread.BeginInvokeOnMainThread(() => (BindingContext as ScanSession)?.DetectedCommand.Execute(values));
		};

		CameraHost.Children.Insert(0, camera);
	}
#endif
}
