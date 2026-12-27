using ApexPost.Branch.Data;
using ApexPost.Client;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

// The printable shipment label (UC4), opened by route from the details page:
// label?trackingNumber=APX-12345678. Only the tracking number is passed; the
// shipment (city, weight) is read from the API when the page appears, and the
// QR code and Code 128 barcode are drawn as images (LabelImages, decision D1).
public sealed partial class LabelViewModel : ViewModelBase, IQueryAttributable
{
	private readonly IShipmentDataService dataService;

	public LabelViewModel(IShipmentDataService dataService)
	{
		this.dataService = dataService;
		TrackingNumber = string.Empty;
	}

	[ObservableProperty]
	public partial string TrackingNumber { get; private set; }

	[ObservableProperty]
	public partial ShipmentResponse? Shipment { get; private set; }

	[ObservableProperty]
	public partial ImageSource? QrCodeImage { get; private set; }

	[ObservableProperty]
	public partial ImageSource? BarcodeImage { get; private set; }

	public void ApplyQueryAttributes(IDictionary<string, object> query)
	{
		if (query.TryGetValue(Routes.TrackingNumber, out var value) && value is string trackingNumber)
			TrackingNumber = trackingNumber;
	}

	// GET /api/v2/shipments/{trackingNumber}, then the two codes, drawn once at
	// twice the size they are shown at, so they stay sharp on a high-density
	// screen and when printed.
	[RelayCommand]
	private Task LoadAsync() => RunAsync(async () =>
	{
		Shipment = await dataService.GetShipmentAsync(TrackingNumber);
		QrCodeImage ??= await LabelImages.CreateAsync(TrackingNumber, ZXing.Net.Maui.BarcodeFormat.QrCode, 400, 400);
		BarcodeImage ??= await LabelImages.CreateAsync(TrackingNumber, ZXing.Net.Maui.BarcodeFormat.Code128, 640, 192);
	});
}
