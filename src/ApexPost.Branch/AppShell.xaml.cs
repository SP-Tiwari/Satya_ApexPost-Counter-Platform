using ApexPost.Branch.Data;
using ApexPost.Branch.ViewModels;
using ApexPost.Branch.Views;
using ApexPost.Client;

namespace ApexPost.Branch;

// Sets the flyout header's BindingContext and gives each flyout page its
// ViewModel, built with the one data service (no DI container, no route
// registration). Each page is created the first time its item is opened.
public partial class AppShell : Shell
{
	public AppShell(IShipmentDataService dataService, StaffTokenResponse staff)
	{
		InitializeComponent();
		FlyoutHeaderGrid.BindingContext = staff;

		DashboardContent.ContentTemplate = new DataTemplate(() => new DashboardPage(new DashboardViewModel(dataService, staff)));
		ShipmentsContent.ContentTemplate = new DataTemplate(() => new ShipmentsPage(new ShipmentsViewModel(dataService)));
		NewShipmentContent.ContentTemplate = new DataTemplate(() => new ShipmentEditPage(new ShipmentEditViewModel(dataService, shipment: null)));
		SettingsContent.ContentTemplate = new DataTemplate(() => new SettingsPage(new SettingsViewModel(staff)));
	}
}
