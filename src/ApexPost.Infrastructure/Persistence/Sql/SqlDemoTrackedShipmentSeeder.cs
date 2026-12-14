using ApexPost.Application.Persistence;
using ApexPost.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ApexPost.Infrastructure.Persistence.Sql;

// Adds the demo tracked shipments from DemoTrackedShipmentData, all or nothing,
// in one commit. It is separate from SqlDemoDataSeeder, which stops on any
// existing branch, so it also works on a database seeded before it existed.
//
// It only looks at the reserved demo tracking numbers: if any of them exists,
// whether seeded earlier or created by hand, it adds nothing. Running it again
// therefore adds nothing, a demo shipment deleted in the admin panel stays
// deleted, and no other shipment is ever read, changed or deleted.
public sealed class SqlDemoTrackedShipmentSeeder(
	ApexPostDbContext database,
	IUnitOfWork unitOfWork,
	TimeProvider timeProvider)
{
	// Returns the number of shipments added: all of them, or 0.
	public async Task<int> InitializeAsync(CancellationToken cancellationToken = default)
	{
		try
		{
			return await unitOfWork.ExecuteInTransactionAsync(async token =>
			{
				var reserved = DemoTrackedShipmentData.DemoTrackingNumbers;
				if (await database.Set<TrackedShipment>()
					.AnyAsync(shipment => reserved.Contains(shipment.TrackingNumber), token)
					.ConfigureAwait(false))
				{
					return 0;
				}

				// Built inside the work, because a retried attempt starts with an
				// empty change tracker.
				var shipments = DemoTrackedShipmentData.Create(timeProvider.GetUtcNow());
				database.Set<TrackedShipment>().AddRange(shipments);
				await unitOfWork.SaveChangesAsync(token).ConfigureAwait(false);
				return shipments.Count;
			},
			cancellationToken).ConfigureAwait(false);
		}
		catch (DuplicateRecordException)
		{
			// Another start seeded them between the check and the insert. The
			// transaction rolled back, so nothing was written twice.
			return 0;
		}
	}
}
