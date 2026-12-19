using ApexPost.Client;

namespace ApexPost.Branch.Data;

// The sample data behind InMemoryShipmentDataService: 26 shipments in every
// status, built with the typed client's own types, so each one has the shape
// GET /api/v2/shipments returns. Each shipment's scans follow its status, as
// the API's would: none while Created, a pickup scan from PickedUp on, an
// in-transit scan from InTransit on, and a final Delivered or Failed scan.
internal static class SampleShipments
{
	private const string CourierId = "COURIER-DEMO-07";

	private static readonly (string TrackingNumber, string Name, string Phone, string Address, string City, decimal WeightKg, ShipmentStatus Status)[] Rows =
	[
		("APX-10000001", "Aarav Sharma", "+919810000001", "12 MG Road", "Bengaluru", 1.20m, ShipmentStatus.Created),
		("APX-10000002", "Diya Patel", "+919810000002", "4 Linking Road", "Mumbai", 0.45m, ShipmentStatus.Created),
		("APX-10000003", "Kabir Singh", "+919810000003", "88 Park Street", "Kolkata", 3.75m, ShipmentStatus.Created),
		("APX-10000004", "Meera Iyer", "+919810000004", "21 Anna Salai", "Chennai", 12.00m, ShipmentStatus.Created),
		("APX-10000005", "Rohan Gupta", "+919810000005", "7 Connaught Place", "Delhi", 0.90m, ShipmentStatus.Created),
		("APX-10000006", "Ananya Rao", "+919810000006", "33 Banjara Hills", "Hyderabad", 2.50m, ShipmentStatus.PickedUp),
		("APX-10000007", "Vihaan Mehta", "+919810000007", "5 FC Road", "Pune", 6.30m, ShipmentStatus.PickedUp),
		("APX-10000008", "Ishita Joshi", "+919810000008", "19 MI Road", "Jaipur", 0.75m, ShipmentStatus.PickedUp),
		("APX-10000009", "Arjun Nair", "+919810000009", "40 Brigade Road", "Bengaluru", 18.40m, ShipmentStatus.InTransit),
		("APX-10000010", "Saanvi Kulkarni", "+919810000010", "2 Marine Drive", "Mumbai", 1.10m, ShipmentStatus.InTransit),
		("APX-10000011", "Aditya Bose", "+919810000011", "65 Salt Lake", "Kolkata", 4.20m, ShipmentStatus.InTransit),
		("APX-10000012", "Kavya Menon", "+919810000012", "9 T Nagar", "Chennai", 0.30m, ShipmentStatus.InTransit),
		("APX-10000013", "Reyansh Kapoor", "+919810000013", "14 Karol Bagh", "Delhi", 25.00m, ShipmentStatus.InTransit),
		("APX-10000014", "Myra Reddy", "+919810000014", "71 Jubilee Hills", "Hyderabad", 2.05m, ShipmentStatus.InTransit),
		("APX-10000015", "Ayaan Deshpande", "+919810000015", "3 Koregaon Park", "Pune", 0.60m, ShipmentStatus.OutForDelivery),
		("APX-10000016", "Aadhya Verma", "+919810000016", "28 C Scheme", "Jaipur", 9.80m, ShipmentStatus.OutForDelivery),
		("APX-10000017", "Krishna Pillai", "+919810000017", "50 Indiranagar", "Bengaluru", 1.50m, ShipmentStatus.OutForDelivery),
		("APX-10000018", "Pari Shah", "+919810000018", "11 Bandra West", "Mumbai", 0.25m, ShipmentStatus.OutForDelivery),
		("APX-10000019", "Atharv Das", "+919810000019", "6 Ballygunge", "Kolkata", 32.50m, ShipmentStatus.OutForDelivery),
		("APX-10000020", "Anika Krishnan", "+919810000020", "17 Adyar", "Chennai", 5.00m, ShipmentStatus.Delivered),
		("APX-10000021", "Vivaan Malhotra", "+919810000021", "8 Hauz Khas", "Delhi", 0.80m, ShipmentStatus.Delivered),
		("APX-10000022", "Navya Chowdary", "+919810000022", "45 Madhapur", "Hyderabad", 3.30m, ShipmentStatus.Delivered),
		("APX-10000023", "Shaurya Pawar", "+919810000023", "23 Baner Road", "Pune", 14.75m, ShipmentStatus.Delivered),
		("APX-10000024", "Riya Agarwal", "+919810000024", "36 Vaishali Nagar", "Jaipur", 0.55m, ShipmentStatus.Delivered),
		("APX-10000025", "Dhruv Hegde", "+919810000025", "90 Whitefield", "Bengaluru", 7.10m, ShipmentStatus.Failed),
		("APX-10000026", "Tara Kaur", "+919810000026", "15 Andheri East", "Mumbai", 1.95m, ShipmentStatus.Failed)
	];

	public static List<ShipmentResponse> CreateShipments() =>
		[.. Rows.Select(row => new ShipmentResponse
		{
			TrackingNumber = row.TrackingNumber,
			Recipient = new RecipientResponse
			{
				Name = row.Name,
				Phone = row.Phone,
				Address = row.Address,
				City = row.City
			},
			WeightKg = row.WeightKg,
			Status = row.Status
		})];

	// The scan history for each sample shipment, oldest first, keyed by
	// tracking number. Times count back from now so the history looks recent.
	public static Dictionary<string, List<ScanResponse>> CreateScans(IEnumerable<ShipmentResponse> shipments, DateTimeOffset now)
	{
		var scans = new Dictionary<string, List<ScanResponse>>(StringComparer.OrdinalIgnoreCase);
		foreach (var shipment in shipments)
		{
			var history = new List<ScanResponse>();
			var city = shipment.Recipient.City;
			if (shipment.Status >= ShipmentStatus.PickedUp)
				history.Add(Scan(ShipmentScanType.Pickup, $"ApexPost {city} branch", now.AddHours(-30)));
			if (shipment.Status >= ShipmentStatus.InTransit)
				history.Add(Scan(ShipmentScanType.InTransit, $"{city} sorting hub", now.AddHours(-18)));
			if (shipment.Status == ShipmentStatus.Delivered)
				history.Add(Scan(ShipmentScanType.Delivered, shipment.Recipient.Address, now.AddHours(-3)));
			if (shipment.Status == ShipmentStatus.Failed)
				history.Add(Scan(ShipmentScanType.Failed, shipment.Recipient.Address, now.AddHours(-3), "Recipient not available"));

			scans[shipment.TrackingNumber] = history;
		}
		return scans;
	}

	private static ScanResponse Scan(ShipmentScanType type, string location, DateTimeOffset scannedAtUtc, string? notes = null) =>
		new()
		{
			ScanId = $"scan::{Guid.NewGuid()}",
			ScanType = type,
			CourierId = CourierId,
			Location = location,
			ScannedAtUtc = scannedAtUtc,
			Notes = notes
		};
}
