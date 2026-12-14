using ApexPost.Domain.Entities;
using ApexPost.Domain.Enums;
using ApexPost.Domain.ValueObjects;

namespace ApexPost.Infrastructure.Persistence;

// The fictional tracked shipments for the admin panel demo. They are kept apart
// from DemoDataInitializer's branch, staff and product seed, because that seed
// runs only on an empty database, while these are added to one that may
// already hold it. SqlDemoTrackedShipmentSeeder writes them to SQL Server.
//
// Every shipment is built through the domain model: the constructor, then one
// ChangeStatus call per lifecycle step, so ShipmentStatusTransitionRule checks
// each step, and AddScan for the history. The data is the same on every call
// apart from the times, which are relative to the seeding time.
public static class DemoTrackedShipmentData
{
	private const int FirstNumber = 90000001;
	private const int ShipmentCount = 26;
	private const string DemoCourierPrefix = "COURIER-DEMO-";
	private const int DemoCourierCount = 5;
	private const string Mumbai = "Mumbai";

	// Statuses in lifecycle order with how many demo shipments end in each.
	public static IReadOnlyList<(ShipmentStatus Status, int Count)> StatusDistribution { get; } =
	[
		(ShipmentStatus.Created, 5),
		(ShipmentStatus.PickedUp, 3),
		(ShipmentStatus.InTransit, 5),
		(ShipmentStatus.OutForDelivery, 7),
		(ShipmentStatus.Delivered, 6),
		(ShipmentStatus.Failed, 0)
	];

	// The reserved demo range, APX-90000001 to APX-90000026. Manually created
	// shipments outside it are never read or changed by the seeder.
	public static IReadOnlyList<string> DemoTrackingNumbers { get; } =
		Enumerable.Range(0, ShipmentCount)
			.Select(index => $"APX-{FirstNumber + index:00000000}")
			.ToArray();

	public static IReadOnlyList<TrackedShipment> Create(DateTimeOffset seededAtUtc)
	{
		var statuses = StatusDistribution
			.SelectMany(entry => Enumerable.Repeat(entry.Status, entry.Count))
			.ToArray();
		if (statuses.Length != ShipmentCount || Recipients.Count != ShipmentCount)
			throw new InvalidOperationException("Every demo recipient needs exactly one status.");

		var shipments = new List<TrackedShipment>(statuses.Length);
		for (var index = 0; index < statuses.Length; index++)
		{
			// The position within the status group varies the history.
			var positionInGroup = statuses.Take(index).Count(status => status == statuses[index]);
			shipments.Add(CreateShipment(index, statuses[index], positionInGroup, seededAtUtc));
		}

		return shipments;
	}

	private static TrackedShipment CreateShipment(
		int index,
		ShipmentStatus status,
		int positionInGroup,
		DateTimeOffset seededAtUtc)
	{
		var recipient = Recipients[index];
		var shipment = new TrackedShipment(
			DemoTrackingNumbers[index],
			recipient.Name,
			recipient.Phone,
			recipient.Address,
			recipient.City,
			new Weight(recipient.WeightKg));

		if (status == ShipmentStatus.Created)
			return shipment;

		var courierId = $"{DemoCourierPrefix}{index % DemoCourierCount + 1:00}";
		var scans = new ScanWriter(shipment, index, courierId);

		// Older statuses started earlier, so every history ends in the past:
		// a few hours ago for a pickup, about four to seven days ago for a delivery.
		var pickedUpAt = status switch
		{
			ShipmentStatus.PickedUp => seededAtUtc.AddMinutes(-(120 + positionInGroup * 90)),
			ShipmentStatus.InTransit => seededAtUtc.AddHours(-(30 + positionInGroup * 5)),
			ShipmentStatus.OutForDelivery => seededAtUtc.AddHours(-(50 + positionInGroup * 4)),
			_ => seededAtUtc.AddHours(-(130 + positionInGroup * 6))
		};
		var transitInterval = status switch
		{
			ShipmentStatus.InTransit => TimeSpan.FromHours(6),
			ShipmentStatus.OutForDelivery => TimeSpan.FromHours(8),
			_ => TimeSpan.FromHours(10)
		};

		scans.Add(ShipmentScanType.Pickup, OriginCounters[index % OriginCounters.Length],
			pickedUpAt, "Collected from the sender at the counter");
		shipment.ChangeStatus(ShipmentStatus.PickedUp);
		if (status == ShipmentStatus.PickedUp)
			return shipment;

		// One or two hub scans, alternating: through a sorting centre first when
		// there are two, always ending at the recipient city's delivery hub.
		var transitCount = 1 + positionInGroup % 2;
		var scannedAt = pickedUpAt;
		for (var hop = 0; hop < transitCount; hop++)
		{
			scannedAt += transitInterval;
			var location = hop == transitCount - 1
				? $"{recipient.City} delivery hub"
				: SortingCentres[index % SortingCentres.Length];
			scans.Add(ShipmentScanType.InTransit, location, scannedAt, notes: null);
		}

		shipment.ChangeStatus(ShipmentStatus.InTransit);
		if (status == ShipmentStatus.InTransit)
			return shipment;

		shipment.ChangeStatus(ShipmentStatus.OutForDelivery);
		if (status == ShipmentStatus.OutForDelivery)
			return shipment;

		scans.Add(ShipmentScanType.Delivered, recipient.City, scannedAt.AddHours(14),
			positionInGroup % 2 == 0 ? "Delivered to the recipient" : "Signed for by a family member");
		shipment.ChangeStatus(ShipmentStatus.Delivered);
		return shipment;
	}

	// Gives each scan of one shipment a fixed ID: the shipment's number and the
	// scan's position, in a GUID that no device would generate.
	private sealed class ScanWriter(TrackedShipment shipment, int shipmentIndex, string courierId)
	{
		private int _position;

		public void Add(ShipmentScanType type, string location, DateTimeOffset scannedAtUtc, string? notes)
		{
			_position++;
			var scanId = $"scan::5eed0000-0000-4000-8000-{FirstNumber + shipmentIndex:00000000}{_position:0000}";
			shipment.AddScan(new TrackedShipmentScan(scanId, type, courierId, location, scannedAtUtc, notes));
		}
	}

	private sealed record Recipient(string Name, string Phone, string Address, string City, decimal WeightKg);

	private static readonly string[] OriginCounters =
	[
		"Pune GPO counter",
		"Mumbai Fort counter",
		"Delhi Connaught Place counter",
		"Bengaluru MG Road counter",
		"Hyderabad Abids counter",
		"Chennai Anna Salai counter"
	];

	private static readonly string[] SortingCentres =
	[
		"Nagpur sorting centre",
		"Bhopal sorting centre",
		"Vijayawada sorting centre",
		"Nashik sorting centre"
	];

	// Fictional people at fictional addresses. Phone numbers come from one
	// made-up block and satisfy the API's E.164 rule.
	private static IReadOnlyList<Recipient> Recipients { get; } =
	[
		new("Aarav Kulkarni", "+919000000101", "12 Lakeview Lane, Kothrud", "Pune", 1.2m),
		new("Meera Iyer", "+919000000102", "7 Palm Grove Road, Adyar", "Chennai", 0.5m),
		new("Kabir Malhotra", "+919000000103", "Flat 304, Sunrise Towers, Andheri East", Mumbai, 3.8m),
		new("Ananya Reddy", "+919000000104", "21 Banyan Street, Banjara Hills", "Hyderabad", 2.0m),
		new("Rohan Das", "+919000000105", "45 College Row, Salt Lake", "Kolkata", 0.8m),
		new("Ishita Sharma", "+919000000106", "9 Rose Garden Marg, Vaishali Nagar", "Jaipur", 4.5m),
		new("Vikram Nair", "+919000000107", "Flat 12B, Harbour View, Colaba", Mumbai, 1.6m),
		new("Priya Menon", "+919000000108", "33 Jasmine Cross, Indiranagar", "Bengaluru", 0.3m),
		new("Arjun Mehta", "+919000000109", "18 Ridge Road, Model Town", "Delhi", 6.2m),
		new("Sneha Patil", "+919000000110", "5 Orchard Lane, Aundh", "Pune", 2.7m),
		new("Karthik Subramanian", "+919000000111", "62 Temple View Street, Mylapore", "Chennai", 1.1m),
		new("Neha Gupta", "+919000000112", "14 Maple Avenue, Gomti Nagar", "Lucknow", 0.9m),
		new("Aditya Joshi", "+919000000113", "Flat 701, Skyline Residency, Powai", Mumbai, 12.5m),
		new("Divya Rao", "+919000000114", "27 Lotus Road, Jayanagar", "Bengaluru", 3.3m),
		new("Siddharth Bose", "+919000000115", "8 Lake Terrace, Ballygunge", "Kolkata", 2.2m),
		new("Pooja Agarwal", "+919000000116", "41 Mango Grove, Malviya Nagar", "Jaipur", 0.6m),
		new("Rahul Verma", "+919000000117", "3 Cedar Court, Dwarka Sector 10", "Delhi", 5.0m),
		new("Kavya Pillai", "+919000000118", "16 Coconut Lane, Kakkanad", "Kochi", 1.4m),
		new("Nikhil Chatterjee", "+919000000119", "52 Riverside Road, New Town", "Kolkata", 7.8m),
		new("Tanvi Deshmukh", "+919000000120", "11 Hilltop Colony, Baner", "Pune", 0.4m),
		new("Harsh Vardhan", "+919000000121", "29 Neem Street, Kondapur", "Hyderabad", 2.9m),
		new("Riya Kapoor", "+919000000122", "Flat 5A, Garden Heights, Vasant Kunj", "Delhi", 1.8m),
		new("Manish Shetty", "+919000000123", "6 Seaside Avenue, Bandra West", Mumbai, 18.0m),
		new("Lakshmi Narayanan", "+919000000124", "37 Gandhi Road, T. Nagar", "Chennai", 0.7m),
		new("Gaurav Saxena", "+919000000125", "24 Silver Oak Lane, Hazratganj", "Lucknow", 4.1m),
		new("Aisha Khan", "+919000000126", "15 Tulip Enclave, Whitefield", "Bengaluru", 2.4m)
	];
}
