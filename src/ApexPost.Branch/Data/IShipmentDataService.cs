using ApexPost.Client;

namespace ApexPost.Branch.Data;

// What the screens need from the ApexPost API, one method per API call in the
// assignment's table. Two classes implement it: InMemoryShipmentDataService
// (Week 7, sample data) and ApiShipmentDataService (Week 8, the live API
// through the typed client). Both use the typed client's own types, so both
// return exactly the shapes the API returns, and both report a refusal the
// same way the typed client does: ApiException<ProblemDetails> or
// ApiException<ValidationProblemDetails> with the API's status code. Swapping
// one for the other therefore needs no change to any page.
public interface IShipmentDataService
{
	// POST /api/v2/auth/token. The token is kept in memory until SignOut.
	Task<StaffTokenResponse> SignInAsync(string staffId, string password);

	// Forgets the in-memory token. No API call.
	void SignOut();

	// GET /api/v2/shipments?page=&pageSize=&status=&city=
	Task<ShipmentPageResponse> ListShipmentsAsync(int page, int pageSize, ShipmentStatus? status, string? city);

	// GET /api/v2/shipments/{trackingNumber}
	Task<ShipmentResponse> GetShipmentAsync(string trackingNumber);

	// GET /api/v2/shipments/{trackingNumber}/scans
	Task<IReadOnlyList<ScanResponse>> GetScansAsync(string trackingNumber);

	// POST /api/v2/shipments
	Task<ShipmentResponse> CreateShipmentAsync(CreateShipmentRequest request);

	// PUT /api/v2/shipments/{trackingNumber}
	Task<ShipmentResponse> UpdateShipmentAsync(string trackingNumber, UpdateShipmentRequest request);

	// PATCH /api/v2/shipments/{trackingNumber}/status
	Task<ShipmentResponse> ChangeStatusAsync(string trackingNumber, ShipmentStatus status);

	// DELETE /api/v2/shipments/{trackingNumber}
	Task DeleteShipmentAsync(string trackingNumber);
}
