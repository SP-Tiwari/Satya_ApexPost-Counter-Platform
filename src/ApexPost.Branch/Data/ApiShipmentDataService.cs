using System.Net.Http.Headers;
using ApexPost.Client;

namespace ApexPost.Branch.Data;

// Week 8: the screens' data from the live ApexPost API, through the Week 4
// typed client (ApexPost.Client) for every call; no raw HTTP anywhere in the
// app. The API base address is the one in ApiEndpoints, chosen per platform.
//
// The JWT from sign-in is kept in memory only, for this session: it is set as
// the HttpClient's default Authorization header, so it goes with every call
// after sign-in, and SignOut removes it. The API's refusals are not caught
// here: the typed client throws them as ApiException<ProblemDetails> or
// ApiException<ValidationProblemDetails> with the API's status code, exactly
// as InMemoryShipmentDataService does, and the ViewModels turn them into
// messages (ApiError). A 401 or 403 is never worked around.
public sealed class ApiShipmentDataService : IShipmentDataService
{
	// How long the app waits for an answer before it shows "Can't reach the
	// server." (a sign-in can take several seconds: the API's password hash
	// is deliberately slow).
	private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(30);

	private readonly HttpClient httpClient;
	private readonly ApexPostApiClient client;

	public ApiShipmentDataService()
	{
		httpClient = new HttpClient
		{
			BaseAddress = new Uri(ApiEndpoints.BaseAddress),
			Timeout = RequestTimeout
		};
		client = new ApexPostApiClient(httpClient);
	}

	public async Task<StaffTokenResponse> SignInAsync(string staffId, string password)
	{
		SignOut();
		var token = await client.CreateStaffTokenAsync(new StaffTokenRequest { StaffId = staffId, Password = password });
		httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);
		return token;
	}

	public void SignOut() => httpClient.DefaultRequestHeaders.Authorization = null;

	public Task<ShipmentPageResponse> ListShipmentsAsync(int page, int pageSize, ShipmentStatus? status, string? city) =>
		client.ListShipmentsAsync(page, pageSize, status, string.IsNullOrWhiteSpace(city) ? null : city);

	public Task<ShipmentResponse> GetShipmentAsync(string trackingNumber) =>
		client.GetShipmentAsync(trackingNumber);

	public async Task<IReadOnlyList<ScanResponse>> GetScansAsync(string trackingNumber) =>
		(await client.GetShipmentScansAsync(trackingNumber)).ToArray();

	public Task<ShipmentResponse> CreateShipmentAsync(CreateShipmentRequest request) =>
		client.CreateShipmentAsync(request);

	public Task<ShipmentResponse> UpdateShipmentAsync(string trackingNumber, UpdateShipmentRequest request) =>
		client.ReplaceShipmentAsync(trackingNumber, request);

	public Task<ShipmentResponse> ChangeStatusAsync(string trackingNumber, ShipmentStatus status) =>
		client.ChangeShipmentStatusAsync(trackingNumber, new UpdateStatusRequest { Status = status });

	public Task DeleteShipmentAsync(string trackingNumber) =>
		client.DeleteShipmentAsync(trackingNumber);
}
