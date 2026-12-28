namespace ApexPost.Branch;

// The Shell routes registered with Routing.RegisterRoute (see AppShell), and
// the query parameter names they take. ViewModels navigate with these URIs
// (Shell.Current.GoToAsync), never by creating a page. The flyout routes
// ("//dashboard", "//shipments", "//newshipment", "//settings") are the
// FlyoutItem routes in AppShell.xaml.
public static class Routes
{
	public const string ShipmentDetails = "shipment-details";
	public const string ShipmentEdit = "shipment-edit";
	public const string Scanner = "scanner";
	public const string DispatchBag = "dispatch-bag";
	public const string BagSummary = "bag-summary";
	public const string Intake = "intake";
	public const string BranchFinder = "branch-finder";
	public const string BranchDetails = "branch-details";
	public const string DayReport = "day-report";
	public const string CsvImport = "csv-import";
	public const string Label = "label";

	// Query parameter of the branch details: the branch's ID, such as BR-PUN-01.
	public const string BranchId = "branchId";

	// Navigation parameter of the bag summary: the closed DispatchBag object
	// itself, passed with ShellNavigationQueryParameters (UC3, decision D6).
	public const string Bag = "bag";

	// Query parameter: the shipment's tracking number, such as APX-12345678.
	public const string TrackingNumber = "trackingNumber";

	// Query parameter of the edit page in create mode: the tracking number to
	// pre-fill, when a scanned label has no shipment yet (UC1).
	public const string NewTrackingNumber = "newTrackingNumber";

	// Query parameter of the scanner: why it was opened. One scanner page
	// serves every purpose and returns what it read to the page that opened
	// it, with GoToAsync("..", parameters).
	public const string Purpose = "purpose";

	// Purpose: find a shipment by its label (the global Scan action, UC1).
	public const string PurposeFind = "find";

	// Purpose: check that the parcel's label is the shipment being received
	// (counter intake, UC2).
	public const string PurposeIntake = "intake";

	// Purpose: read one parcel for the dispatch bag (UC3); the scanner shows
	// the bag's counter.
	public const string PurposeBag = "bag";

	// Query parameters of the scanner in bag mode: how many parcels the bag
	// holds and its limit, for the counter.
	public const string BagCount = "bagCount";
	public const string BagLimit = "bagLimit";

	// The scanner's result parameter: the tracking number it read.
	public const string ScannedValue = "scannedValue";

	// scanner?purpose=intake, pushed on the intake page.
	public const string ScanForIntake = $"{Scanner}?{Purpose}={PurposeIntake}";

	// scanner?purpose=bag&bagCount=3&bagLimit=20, pushed on the dispatch bag.
	public static string ScanForBag(int count, int limit) =>
		$"{Scanner}?{Purpose}={PurposeBag}&{BagCount}={count}&{BagLimit}={limit}";

	// The global Scan action: the Shipments list, with the scanner on top of
	// it, so the scanned value returns to the list, which finds the shipment.
	public const string ScanToFind = $"//shipments/{Scanner}?{Purpose}={PurposeFind}";

	// shipment-details?trackingNumber=APX-12345678
	public static string ShipmentDetailsFor(string trackingNumber) =>
		$"{ShipmentDetails}?{TrackingNumber}={Uri.EscapeDataString(trackingNumber)}";

	// shipment-edit?trackingNumber=APX-12345678
	public static string ShipmentEditFor(string trackingNumber) =>
		$"{ShipmentEdit}?{TrackingNumber}={Uri.EscapeDataString(trackingNumber)}";

	// intake?trackingNumber=APX-12345678: receive the parcel at the counter (UC2).
	public static string IntakeFor(string trackingNumber) =>
		$"{Intake}?{TrackingNumber}={Uri.EscapeDataString(trackingNumber)}";

	// label?trackingNumber=APX-12345678: the printable label (UC4).
	public static string LabelFor(string trackingNumber) =>
		$"{Label}?{TrackingNumber}={Uri.EscapeDataString(trackingNumber)}";

	// branch-details?branchId=BR-PUN-01 (UC6).
	public static string BranchDetailsFor(string branchId) =>
		$"{BranchDetails}?{BranchId}={Uri.EscapeDataString(branchId)}";

	// shipment-edit?newTrackingNumber=APX-12345678: create, pre-filled.
	public static string NewShipmentFor(string trackingNumber) =>
		$"{ShipmentEdit}?{NewTrackingNumber}={Uri.EscapeDataString(trackingNumber)}";
}
