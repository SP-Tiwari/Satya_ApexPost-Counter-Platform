using ApexPost.Admin.ApiErrors;
using ApexPost.Client;

namespace ApexPost.Admin.Shipments;

/// <summary>
/// Deletes a shipment through the API and says what the page should do next.
/// The API is the authority: it deletes only a shipment in Created status
/// (409 otherwise) and only for the Admin role (403 otherwise).
/// </summary>
/// <param name="api">The signed-in user's API client.</param>
public sealed class ShipmentDeletion(IApexPostApiClient api)
{
	/// <summary>Deletes the shipment.</summary>
	/// <param name="trackingNumber">The shipment to delete.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	public async Task<ShipmentDeletionResult> DeleteAsync(string trackingNumber, CancellationToken cancellationToken = default)
	{
		if (!TrackingNumbers.IsValid(trackingNumber))
			return ShipmentDeletionResult.Failed(new ApiProblem(404, $"No shipment has tracking number {trackingNumber}.", new Dictionary<string, string[]>()));

		try
		{
			await api.DeleteShipmentAsync(trackingNumber, cancellationToken).ConfigureAwait(false);
			return ShipmentDeletionResult.Deleted;
		}
		catch (Exception exception) when (ApiProblem.From(exception) is { } problem)
		{
			return problem.IsUnauthorized
				? ShipmentDeletionResult.SessionExpired
				: ShipmentDeletionResult.Failed(problem);
		}
	}
}

/// <summary>The outcome of a delete.</summary>
/// <param name="Outcome">What happened.</param>
/// <param name="Problem">The API's refusal, for <see cref="ShipmentDeletionOutcome.Failed"/>.</param>
public sealed record ShipmentDeletionResult(ShipmentDeletionOutcome Outcome, ApiProblem? Problem)
{
	/// <summary>The shipment was deleted.</summary>
	public static ShipmentDeletionResult Deleted { get; } = new(ShipmentDeletionOutcome.Deleted, null);

	/// <summary>The API refused the token: the user must sign in again.</summary>
	public static ShipmentDeletionResult SessionExpired { get; } = new(ShipmentDeletionOutcome.SessionExpired, null);

	/// <summary>The API refused the delete.</summary>
	public static ShipmentDeletionResult Failed(ApiProblem problem) => new(ShipmentDeletionOutcome.Failed, problem);
}

/// <summary>What happened to a delete.</summary>
public enum ShipmentDeletionOutcome
{
	/// <summary>Deleted.</summary>
	Deleted,

	/// <summary>The session is over.</summary>
	SessionExpired,

	/// <summary>Refused; see the problem.</summary>
	Failed
}
