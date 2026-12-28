using ApexPost.Branch.Data;
using ApexPost.Branch.ViewModels;
using ApexPost.Branch.Views;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Storage;
using ZXing.Net.Maui.Controls;

namespace ApexPost.Branch;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.UseMauiCommunityToolkit()
			// ZXing.Net.Maui (decision D1): the camera barcode reader control.
			.UseBarcodeReader()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

		// MAUI's built-in service container. The Shell creates every page it
		// shows (flyout pages and registered routes) through it, so each page
		// receives its ViewModel, and each ViewModel the data service, through
		// the constructor. The data service is still created once: switching
		// to InMemoryShipmentDataService changes this one line only.
		builder.Services.AddSingleton<IShipmentDataService, ApiShipmentDataService>();
		builder.Services.AddSingleton<StaffSession>();
		builder.Services.AddSingleton<IntakeStore>();
		// The Toolkit's file saver (UC7), injected so the report ViewModel does
		// not reach for a static.
		builder.Services.AddSingleton<IFileSaver>(FileSaver.Default);

		builder.Services.AddTransient<DashboardPage>();
		builder.Services.AddTransient<DashboardViewModel>();
		builder.Services.AddTransient<ShipmentsPage>();
		builder.Services.AddTransient<ShipmentsViewModel>();
		builder.Services.AddTransient<ShipmentDetailsPage>();
		builder.Services.AddTransient<ShipmentDetailsViewModel>();
		builder.Services.AddTransient<ShipmentEditPage>();
		builder.Services.AddTransient<ShipmentEditViewModel>();
		builder.Services.AddTransient<SettingsPage>();
		builder.Services.AddTransient<SettingsViewModel>();
		builder.Services.AddTransient<ScannerPage>();
		builder.Services.AddTransient<ScannerViewModel>();
		builder.Services.AddTransient<DispatchBagPage>();
		builder.Services.AddTransient<DispatchBagViewModel>();
		builder.Services.AddTransient<BagSummaryPage>();
		builder.Services.AddTransient<BagSummaryViewModel>();
		builder.Services.AddTransient<IntakePage>();
		builder.Services.AddTransient<IntakeViewModel>();
		builder.Services.AddTransient<BranchFinderPage>();
		builder.Services.AddTransient<BranchFinderViewModel>();
		builder.Services.AddTransient<BranchDetailsPage>();
		builder.Services.AddTransient<BranchDetailsViewModel>();
		builder.Services.AddTransient<DayReportPage>();
		builder.Services.AddTransient<DayReportViewModel>();
		builder.Services.AddTransient<CsvImportPage>();
		builder.Services.AddTransient<CsvImportViewModel>();
		builder.Services.AddTransient<LabelPage>();
		builder.Services.AddTransient<LabelViewModel>();

		HandlerCustomizations.Apply();

		return builder.Build();
	}
}
