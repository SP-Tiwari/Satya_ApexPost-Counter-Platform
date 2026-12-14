using ApexPost.Domain.Entities;
using ApexPost.Domain.Enums;
using ApexPost.Domain.ValueObjects;
using ApexPost.Infrastructure.Persistence;
using ApexPost.Infrastructure.Persistence.Sql;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ApexPost.Infrastructure.Tests.Sql;

// SqlDemoTrackedShipmentSeeder against SQL Server. Every test starts from
// SqlTestHost.ResetAsync, which leaves branches, staff and products in place,
// as on a database the main demo seed has already filled.
[Collection(SqlCollection.Name)]
public sealed class SqlDemoTrackedShipmentSeederTests(SqlTestHost host) : IAsyncLifetime
{
	private const string ManualTrackingNumber = "APX-00000101";

	public Task InitializeAsync() => host.ResetAsync();

	public Task DisposeAsync() => Task.CompletedTask;

	[Fact]
	public async Task FirstRun_OnAnAlreadySeededDatabase_StoresTheExactDistribution()
	{
		var added = await SeedAsync();

		Assert.Equal(26, added);
		var counts = await host.QueryAsync(context => context.Set<TrackedShipment>()
			.GroupBy(shipment => shipment.Status)
			.Select(group => new { group.Key, Count = group.Count() })
			.ToDictionaryAsync(group => group.Key, group => group.Count));
		Assert.Equal(5, counts[ShipmentStatus.Created]);
		Assert.Equal(3, counts[ShipmentStatus.PickedUp]);
		Assert.Equal(5, counts[ShipmentStatus.InTransit]);
		Assert.Equal(7, counts[ShipmentStatus.OutForDelivery]);
		Assert.Equal(6, counts[ShipmentStatus.Delivered]);
		Assert.False(counts.ContainsKey(ShipmentStatus.Failed));
		Assert.Equal(53, await host.QueryAsync(context => context.Set<TrackedShipmentScan>().CountAsync()));
	}

	[Fact]
	public async Task StoredScans_ReadBackInTheirRecordedOrderAndMatchEachStatus()
	{
		await SeedAsync();

		var stored = await host.QueryAsync(context => context.Set<TrackedShipment>()
			.AsNoTracking()
			.Include(shipment => shipment.Scans)
			.ToListAsync());

		Assert.Equal(26, stored.Count);
		var expected = DemoTrackedShipmentData.Create(DateTimeOffset.UtcNow)
			.ToDictionary(shipment => shipment.TrackingNumber);
		foreach (var shipment in stored)
		{
			var byTime = shipment.Scans
				.OrderBy(scan => scan.ScannedAtUtc)
				.Select(scan => (scan.ScanId, scan.ScanType))
				.ToArray();
			var recorded = expected[shipment.TrackingNumber].Scans
				.Select(scan => (scan.ScanId, scan.ScanType))
				.ToArray();
			Assert.Equal(expected[shipment.TrackingNumber].Status, shipment.Status);
			Assert.Equal(recorded, byTime);
			Assert.Equal(byTime.Length, byTime.Select(scan => scan.ScanId).Distinct().Count());
		}
	}

	[Fact]
	public async Task RepeatedRuns_AddNothingAndChangeNothing()
	{
		await SeedAsync();
		var before = await SnapshotAsync();

		var second = await SeedAsync();
		var third = await SeedAsync();

		Assert.Equal(0, second);
		Assert.Equal(0, third);
		Assert.Equal(before, await SnapshotAsync());
	}

	[Fact]
	public async Task ConcurrentRuns_SeedTheShipmentsOnce()
	{
		var results = await Task.WhenAll(SeedAsync(), SeedAsync());

		Assert.Equal(26, results.Sum());
		Assert.Equal(26, await host.QueryAsync(context => context.Set<TrackedShipment>().CountAsync()));
		Assert.Equal(53, await host.QueryAsync(context => context.Set<TrackedShipmentScan>().CountAsync()));
	}

	[Fact]
	public async Task ManualShipmentsAndStaff_AreLeftUntouched()
	{
		await AddManualShipmentAsync(ManualTrackingNumber);
		var manualBefore = await ManualStateAsync(ManualTrackingNumber);
		var staffBefore = await StaffAsync();

		Assert.Equal(26, await SeedAsync());

		Assert.Equal(manualBefore, await ManualStateAsync(ManualTrackingNumber));
		Assert.Equal(staffBefore, await StaffAsync());
		Assert.Equal(27, await host.QueryAsync(context => context.Set<TrackedShipment>().CountAsync()));
	}

	[Fact]
	public async Task AnyReservedNumberAlreadyInUse_AddsNothing()
	{
		// For example a shipment created by hand in the panel inside the range.
		const string taken = "APX-90000013";
		await AddManualShipmentAsync(taken);
		var before = await ManualStateAsync(taken);

		Assert.Equal(0, await SeedAsync());

		Assert.Equal(before, await ManualStateAsync(taken));
		Assert.Equal(1, await host.QueryAsync(context => context.Set<TrackedShipment>().CountAsync()));
	}

	[Fact]
	public async Task ADeletedDemoShipment_IsNotRestored()
	{
		await SeedAsync();
		await host.QueryAsync(async context =>
		{
			var shipment = await context.Set<TrackedShipment>()
				.SingleAsync(shipment => shipment.TrackingNumber == "APX-90000001");
			context.Remove(shipment);
			await context.SaveChangesAsync();
			return true;
		});

		Assert.Equal(0, await SeedAsync());
		Assert.Equal(25, await host.QueryAsync(context => context.Set<TrackedShipment>().CountAsync()));
	}

	private Task<int> SeedAsync() =>
		host.InRequestAsync(services =>
			services.GetRequiredService<SqlDemoTrackedShipmentSeeder>().InitializeAsync());

	private Task<bool> AddManualShipmentAsync(string trackingNumber) =>
		host.QueryAsync(async context =>
		{
			var shipment = new TrackedShipment(
				trackingNumber, "Manual Recipient", "+919876543210", "1 Manual Street", "Pune", new Weight(2.5m));
			shipment.AddScan(new TrackedShipmentScan(
				$"scan::{Guid.NewGuid()}", ShipmentScanType.Pickup, "COURIER-MANUAL", "Pune hub",
				DateTimeOffset.UtcNow.AddHours(-1), "Manual scan"));
			shipment.ChangeStatus(ShipmentStatus.PickedUp);
			context.Add(shipment);
			await context.SaveChangesAsync();
			return true;
		});

	// Everything a change would alter, including the row version.
	private Task<string> ManualStateAsync(string trackingNumber) =>
		host.QueryAsync(async context =>
		{
			var row = await context.Set<TrackedShipment>()
				.AsNoTracking()
				.Where(shipment => shipment.TrackingNumber == trackingNumber)
				.Select(shipment => new
				{
					shipment.RecipientName,
					shipment.RecipientPhone,
					shipment.RecipientAddress,
					shipment.RecipientCity,
					shipment.Weight,
					shipment.Status,
					RowVersion = EF.Property<byte[]>(shipment, "RowVersion"),
					Scans = shipment.Scans.Select(scan => scan.ScanId + "|" + scan.ScanType).ToList()
				})
				.SingleAsync();
			return $"{row.RecipientName}|{row.RecipientPhone}|{row.RecipientAddress}|{row.RecipientCity}|" +
				$"{row.Weight.Kilograms}|{row.Status}|{Convert.ToHexString(row.RowVersion)}|{string.Join(",", row.Scans)}";
		});

	private Task<string[]> StaffAsync() =>
		host.QueryAsync(async context => (await context.Staff
			.AsNoTracking()
			.Select(staff => new { staff.Id, staff.Name, staff.Email, staff.Role, staff.IsActive })
			.ToListAsync())
			.Select(staff => $"{staff.Id}|{staff.Name}|{staff.Email}|{staff.Role}|{staff.IsActive}")
			.Order(StringComparer.Ordinal)
			.ToArray());

	private Task<string[]> SnapshotAsync() =>
		host.QueryAsync(async context => (await context.Set<TrackedShipmentScan>()
			.AsNoTracking()
			.Select(scan => new
			{
				TrackingNumber = EF.Property<string>(scan, "TrackingNumber"),
				scan.ScanId,
				scan.ScannedAtUtc
			})
			.ToListAsync())
			.Select(scan => $"{scan.TrackingNumber}|{scan.ScanId}|{scan.ScannedAtUtc:O}")
			.Concat(await context.Set<TrackedShipment>()
				.AsNoTracking()
				.Select(shipment => shipment.TrackingNumber + "|" + shipment.Status)
				.ToListAsync())
			.Order(StringComparer.Ordinal)
			.ToArray());
}
