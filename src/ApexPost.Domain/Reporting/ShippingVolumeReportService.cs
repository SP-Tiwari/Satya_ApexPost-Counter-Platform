using System.Diagnostics.CodeAnalysis;
namespace ApexPost.Domain.Reporting;

public sealed record ShippingVolumeReportRow(
	string DestinationZone,
	ShippingServiceLevel ServiceLevel,
	int ShipmentCount);

[SuppressMessage("Performance", "CA1822:Mark members as static", Justification = DesignJustifications.StatelessDomainObject)]
[SuppressMessage("Minor Code Smell", "S2325:Methods and properties that don't access instance data should be static", Justification = DesignJustifications.StatelessDomainObject)]
public sealed class ShippingVolumeReportService
{
	public IReadOnlyList<ShippingVolumeReportRow> CreateReport(
		IEnumerable<ShippingItem> shippingItems)
	{
		ArgumentNullException.ThrowIfNull(shippingItems);

		var counts = new Dictionary<(string DestinationZone, ShippingServiceLevel ServiceLevel), int>();
		foreach (var shippingItem in shippingItems)
		{
			ArgumentNullException.ThrowIfNull(shippingItem);

			var key = (shippingItem.DestinationZone, shippingItem.ServiceLevel);
			counts[key] = checked(counts.GetValueOrDefault(key) + 1);
		}

		return counts
			.Select(pair => new ShippingVolumeReportRow(
				pair.Key.DestinationZone,
				pair.Key.ServiceLevel,
				pair.Value))
			.OrderBy(row => row.DestinationZone, StringComparer.Ordinal)
			.ThenBy(row => row.ServiceLevel)
			.ToArray();
	}
}
