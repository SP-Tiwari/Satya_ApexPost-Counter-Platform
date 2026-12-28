using ApexPost.Branch.Views;
using ApexPost.Client;

namespace ApexPost.Branch;

// The app's Shell. Its BindingContext is the signed-in member of staff, shown
// in the flyout header. The flyout pages are created by the Shell through the
// service container (ContentTemplate in AppShell.xaml), as are the pages of
// the registered routes below.
public partial class AppShell : Shell
{
	// Routes are global, so they are registered once, however many times a
	// new Shell is created by signing in again.
	static AppShell()
	{
		Routing.RegisterRoute(Routes.ShipmentDetails, typeof(ShipmentDetailsPage));
		Routing.RegisterRoute(Routes.ShipmentEdit, typeof(ShipmentEditPage));
		Routing.RegisterRoute(Routes.Scanner, typeof(ScannerPage));
		Routing.RegisterRoute(Routes.DispatchBag, typeof(DispatchBagPage));
		Routing.RegisterRoute(Routes.BagSummary, typeof(BagSummaryPage));
		Routing.RegisterRoute(Routes.Intake, typeof(IntakePage));
		Routing.RegisterRoute(Routes.BranchFinder, typeof(BranchFinderPage));
		Routing.RegisterRoute(Routes.BranchDetails, typeof(BranchDetailsPage));
		Routing.RegisterRoute(Routes.DayReport, typeof(DayReportPage));
		Routing.RegisterRoute(Routes.CsvImport, typeof(CsvImportPage));
		Routing.RegisterRoute(Routes.Label, typeof(LabelPage));
	}

	public AppShell(StaffTokenResponse staff)
	{
		InitializeComponent();
		BindingContext = staff;
	}
}
