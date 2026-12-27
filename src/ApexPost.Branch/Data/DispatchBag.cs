using System.Collections.ObjectModel;
using ApexPost.Client;

namespace ApexPost.Branch.Data;

// A dispatch bag (UC3): the parcels scanned into one bag before it leaves the
// branch, its opening and closing times, and how many duplicate scans were
// rejected. It lives on the device only; the API has no bag endpoint (see the
// API gaps in WEEK9-DESIGN.md). When the bag is closed, this whole object is
// passed to the summary page by route (a complex object between ViewModels,
// decision D6), because the summary shows exactly what was scanned, which the
// API could not give back.
public sealed class DispatchBag
{
	public DispatchBag(string staffId, int limit)
	{
		OpenedAt = DateTime.Now;
		Id = $"BAG-{OpenedAt:yyyyMMdd-HHmmss}";
		StaffId = staffId;
		Limit = limit;
	}

	public string Id { get; }

	public string StaffId { get; }

	public DateTime OpenedAt { get; }

	public DateTime? ClosedAt { get; private set; }

	// The bag limit from Settings when the bag was opened (decision D7).
	public int Limit { get; }

	public List<BagItem> Items { get; } = [];

	public int Count => Items.Count;

	public bool IsFull => Count >= Limit;

	// How many scans were refused because the parcel was already in the bag.
	public int DuplicatesRejected { get; private set; }

	public void RejectDuplicate() => DuplicatesRejected++;

	public decimal TotalWeightKg => Items.Sum(item => item.WeightKg);

	public bool Contains(string trackingNumber) =>
		Items.Exists(item => item.TrackingNumber == trackingNumber);

	public void Add(BagItem item) => Items.Add(item);

	public void Close() => ClosedAt = DateTime.Now;
}

// One scanned parcel, with what the API returned for it at scan time.
public sealed record BagItem(string TrackingNumber, string City, decimal WeightKg, ShipmentStatus Status, DateTime ScannedAt)
{
	public static BagItem From(ShipmentResponse shipment) =>
		new(shipment.TrackingNumber, shipment.Recipient.City, shipment.WeightKg, shipment.Status, DateTime.Now);
}

// The parcels of one destination city, a group of the bag's grouped
// CollectionView (UC3, Part F).
public sealed class BagGroup(string city) : ObservableCollection<BagItem>
{
	public string City { get; } = city;
}
