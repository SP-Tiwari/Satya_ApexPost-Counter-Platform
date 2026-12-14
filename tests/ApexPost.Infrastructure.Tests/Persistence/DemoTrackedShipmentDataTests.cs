using System.Text.RegularExpressions;
using ApexPost.Domain.Entities;
using ApexPost.Domain.Enums;
using ApexPost.Infrastructure.Persistence;

namespace ApexPost.Infrastructure.Tests.Persistence;

// The demo tracked shipments' content. SqlDemoTrackedShipmentSeederTests
// writes them to SQL Server and checks the all-or-nothing rule.
public sealed partial class DemoTrackedShipmentDataTests
{
	private static readonly DateTimeOffset SeededAtUtc =
		new(2026, 12, 13, 12, 0, 0, TimeSpan.Zero);

	// The API's limits for the editable details (ShipmentDetailsRequest), so
	// every demo shipment can be saved unchanged from the admin panel's edit form.
	[GeneratedRegex(@"^\+[1-9][0-9]{7,14}$")]
	private static partial Regex ApiPhonePattern();

	private static IReadOnlyList<TrackedShipment> Shipments => DemoTrackedShipmentData.Create(SeededAtUtc);

	[Fact]
	public void Create_GivesTheExactStatusDistribution()
	{
		var counts = Enum.GetValues<ShipmentStatus>()
			.ToDictionary(status => status, status => Shipments.Count(shipment => shipment.Status == status));

		Assert.Equal(26, Shipments.Count);
		Assert.Equal(5, counts[ShipmentStatus.Created]);
		Assert.Equal(3, counts[ShipmentStatus.PickedUp]);
		Assert.Equal(5, counts[ShipmentStatus.InTransit]);
		Assert.Equal(7, counts[ShipmentStatus.OutForDelivery]);
		Assert.Equal(6, counts[ShipmentStatus.Delivered]);
		Assert.Equal(0, counts[ShipmentStatus.Failed]);
	}

	[Fact]
	public void Create_UsesEachReservedTrackingNumberOnce()
	{
		var numbers = Shipments.Select(shipment => shipment.TrackingNumber).ToArray();
		var expected = Enumerable.Range(90000001, 26).Select(number => $"APX-{number}").ToArray();

		Assert.Equal(expected, numbers);
		Assert.Equal(expected, DemoTrackedShipmentData.DemoTrackingNumbers);
	}

	[Fact]
	public void Create_GivesEachStatusTheScanHistoryOfItsLifecycle()
	{
		foreach (var shipment in Shipments)
		{
			var types = History(shipment).Select(scan => scan.ScanType).ToArray();
			switch (shipment.Status)
			{
				case ShipmentStatus.Created:
					Assert.Empty(types);
					break;
				case ShipmentStatus.PickedUp:
					Assert.Equal([ShipmentScanType.Pickup], types);
					break;
				case ShipmentStatus.InTransit or ShipmentStatus.OutForDelivery:
					Assert.Equal(ShipmentScanType.Pickup, types[0]);
					Assert.InRange(types.Length - 1, 1, 2);
					Assert.All(types[1..], type => Assert.Equal(ShipmentScanType.InTransit, type));
					break;
				case ShipmentStatus.Delivered:
					Assert.Equal(ShipmentScanType.Pickup, types[0]);
					Assert.Equal(ShipmentScanType.Delivered, types[^1]);
					Assert.InRange(types.Length - 2, 1, 2);
					Assert.All(types[1..^1], type => Assert.Equal(ShipmentScanType.InTransit, type));
					break;
				default:
					Assert.Fail($"{shipment.TrackingNumber} has an unexpected status {shipment.Status}.");
					break;
			}
		}
	}

	[Fact]
	public void Create_HasFiftyThreeScansWithUniqueValidIds()
	{
		var scans = Shipments.SelectMany(shipment => shipment.Scans).ToArray();

		Assert.Equal(53, scans.Length);
		Assert.All(scans, scan => Assert.True(TrackedShipmentScan.IsValidScanId(scan.ScanId)));
		Assert.Equal(scans.Length, scans.Select(scan => scan.ScanId).Distinct(StringComparer.OrdinalIgnoreCase).Count());
		Assert.DoesNotContain(scans, scan => scan.ScanType == ShipmentScanType.Failed);
	}

	[Fact]
	public void Create_RecordsEachShipmentsScansInStrictTimeOrderBeforeSeeding()
	{
		foreach (var shipment in Shipments)
		{
			var times = shipment.Scans.Select(scan => scan.ScannedAtUtc).ToArray();
			for (var index = 1; index < times.Length; index++)
				Assert.True(times[index] > times[index - 1], $"{shipment.TrackingNumber} has scans out of order.");
			Assert.All(times, time => Assert.True(time < SeededAtUtc));
			// The history order the admin panel shows is the order they were recorded in.
			Assert.Same(shipment.Scans.Count == 0 ? null : shipment.Scans[^1], shipment.LatestScan);
		}
	}

	[Fact]
	public void Create_EndsDeliveriesInTheRecipientsCityAndHubScansAtItsDeliveryHub()
	{
		foreach (var shipment in Shipments.Where(shipment => shipment.Scans.Count > 1))
		{
			var lastHub = shipment.Scans.Last(scan => scan.ScanType == ShipmentScanType.InTransit);
			Assert.Equal($"{shipment.RecipientCity} delivery hub", lastHub.Location);
			if (shipment.Status == ShipmentStatus.Delivered)
				Assert.Equal(shipment.RecipientCity, shipment.Scans[^1].Location);
		}
	}

	[Fact]
	public void Create_SatisfiesTheApiValidationRules()
	{
		Assert.All(Shipments, shipment =>
		{
			Assert.InRange(shipment.RecipientName.Length, 1, 100);
			Assert.InRange(shipment.RecipientPhone.Length, 1, 20);
			Assert.Matches(ApiPhonePattern(), shipment.RecipientPhone);
			Assert.InRange(shipment.RecipientAddress.Length, 1, 200);
			Assert.InRange(shipment.RecipientCity.Length, 1, 100);
			Assert.InRange(shipment.Weight.Kilograms, 0.1m, 70m);
			Assert.All(shipment.Scans, scan =>
			{
				Assert.InRange(scan.CourierId.Length, 1, 50);
				Assert.InRange(scan.Location.Length, 1, 200);
				Assert.True(scan.Notes is null || scan.Notes.Length <= 500);
			});
		});
	}

	[Fact]
	public void Create_VariesRecipientsCitiesAndCouriers()
	{
		Assert.Equal(26, Shipments.Select(shipment => shipment.RecipientName).Distinct().Count());
		Assert.Equal(26, Shipments.Select(shipment => shipment.RecipientPhone).Distinct().Count());
		Assert.True(Shipments.Select(shipment => shipment.RecipientCity).Distinct().Count() >= 6);
		Assert.Equal(5, Shipments.SelectMany(shipment => shipment.Scans).Select(scan => scan.CourierId).Distinct().Count());
	}

	[Fact]
	public void Create_LetsOnlyNotYetCollectedShipmentsBeDeleted()
	{
		Assert.All(Shipments, shipment =>
			Assert.Equal(shipment.Status == ShipmentStatus.Created, shipment.CanBeDeleted));
	}

	[Fact]
	public void Create_GivesTheSameDataOnEveryCall()
	{
		static string[] Describe(IEnumerable<TrackedShipment> shipments) =>
			shipments.SelectMany(shipment => shipment.Scans
				.Select(scan => $"{shipment.TrackingNumber}|{shipment.Status}|{scan.ScanId}|{scan.ScanType}|{scan.ScannedAtUtc:O}|{scan.Location}")
				.DefaultIfEmpty($"{shipment.TrackingNumber}|{shipment.Status}"))
			.ToArray();

		Assert.Equal(Describe(Shipments), Describe(Shipments));
	}

	private static IEnumerable<TrackedShipmentScan> History(TrackedShipment shipment) =>
		shipment.Scans.OrderBy(scan => scan.ScannedAtUtc).ThenBy(scan => scan.ScanId, StringComparer.Ordinal);
}
