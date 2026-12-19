using System.Globalization;
using ApexPost.Client;

namespace ApexPost.Branch.Data;

// Week 7: the screens run on sample data held in memory, before the app talks
// to the live API in Week 8. It stands in for the API, so it answers the way
// the API answers: the same types, the same paging and filters, and the same
// refusals for the cases the screens must handle (401, 403, 404, 409 and a
// 400 for a missing required field), raised as the typed client's own
// ApiException. It adds no rule of its own; anything the API checks that is
// not listed here is checked only by the live API.
public sealed class InMemoryShipmentDataService : IShipmentDataService
{
	private const string AdminRole = "Admin";
	private const string StaffRole = "Staff";

	// The two demo logins documented in ADMIN-PANEL.md: an administrator, who
	// may change shipments, and a counter clerk, who may only read them. The
	// in-memory sign-in accepts any password for these IDs; the real password
	// check is the API's.
	private static readonly Dictionary<string, (string Name, string Role, string StaffRole)> Staff =
		new(StringComparer.OrdinalIgnoreCase)
		{
			["demo-staff-04"] = ("Demo Administrator", AdminRole, "Administrator"),
			["demo-staff-01"] = ("Demo Counter Clerk", StaffRole, "CounterClerk")
		};

	// A short pause on every call, so loading indicators can be seen as they
	// would be against the network.
	private static readonly TimeSpan SimulatedLatency = TimeSpan.FromMilliseconds(300);

	private readonly List<ShipmentResponse> shipments;
	private readonly Dictionary<string, List<ScanResponse>> scans;
	private string? signedInRole;

	public InMemoryShipmentDataService()
	{
		shipments = SampleShipments.CreateShipments();
		scans = SampleShipments.CreateScans(shipments, DateTimeOffset.UtcNow);
		foreach (var shipment in shipments)
			shipment.LatestScan = LatestScanOf(shipment.TrackingNumber);
	}

	public async Task<StaffTokenResponse> SignInAsync(string staffId, string password)
	{
		await Task.Delay(SimulatedLatency);
		if (string.IsNullOrWhiteSpace(password) || !Staff.TryGetValue(staffId.Trim(), out var staff))
			throw Problem(401, "The staff ID or password is incorrect.");

		signedInRole = staff.Role;
		return new StaffTokenResponse
		{
			AccessToken = "in-memory-session",
			TokenType = "Bearer",
			ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(60),
			StaffId = staffId.Trim(),
			Name = staff.Name,
			Role = staff.Role,
			StaffRole = staff.StaffRole
		};
	}

	public void SignOut() => signedInRole = null;

	public async Task<ShipmentPageResponse> ListShipmentsAsync(int page, int pageSize, ShipmentStatus? status, string? city)
	{
		await Task.Delay(SimulatedLatency);
		EnsureSignedIn();

		// The API's filters: an exact status, and an exact city after trimming
		// (case-insensitive, like the database), ordered by tracking number.
		var matching = shipments
			.Where(shipment => status is null || shipment.Status == status)
			.Where(shipment => string.IsNullOrWhiteSpace(city)
				|| string.Equals(shipment.Recipient.City, city.Trim(), StringComparison.OrdinalIgnoreCase))
			.OrderBy(shipment => shipment.TrackingNumber, StringComparer.Ordinal)
			.ToList();

		return new ShipmentPageResponse
		{
			Items = [.. matching.Skip((page - 1) * pageSize).Take(pageSize).Select(Copy)],
			Page = page,
			PageSize = pageSize,
			TotalCount = matching.Count
		};
	}

	public async Task<ShipmentResponse> GetShipmentAsync(string trackingNumber)
	{
		await Task.Delay(SimulatedLatency);
		EnsureSignedIn();
		return Copy(Find(trackingNumber));
	}

	public async Task<IReadOnlyList<ScanResponse>> GetScansAsync(string trackingNumber)
	{
		await Task.Delay(SimulatedLatency);
		EnsureSignedIn();
		Find(trackingNumber);
		return scans[trackingNumber].ToArray();
	}

	public async Task<ShipmentResponse> CreateShipmentAsync(CreateShipmentRequest request)
	{
		await Task.Delay(SimulatedLatency);
		EnsureAdmin();
		EnsureRequired(
			("TrackingNumber", request.TrackingNumber),
			("RecipientName", request.RecipientName),
			("RecipientPhone", request.RecipientPhone),
			("RecipientAddress", request.RecipientAddress),
			("RecipientCity", request.RecipientCity),
			("WeightKg", request.WeightKg?.ToString(CultureInfo.InvariantCulture)));

		var trackingNumber = request.TrackingNumber!.Trim();
		if (shipments.Exists(shipment => string.Equals(shipment.TrackingNumber, trackingNumber, StringComparison.OrdinalIgnoreCase)))
			throw Problem(409, "The shipment's current state refuses this request.",
				$"A shipment with tracking number {trackingNumber} already exists.");

		var shipment = new ShipmentResponse
		{
			TrackingNumber = trackingNumber,
			Recipient = new RecipientResponse
			{
				Name = request.RecipientName!,
				Phone = request.RecipientPhone!,
				Address = request.RecipientAddress!,
				City = request.RecipientCity!
			},
			WeightKg = request.WeightKg!.Value,
			Status = ShipmentStatus.Created
		};
		shipments.Add(shipment);
		scans[trackingNumber] = [];
		return Copy(shipment);
	}

	public async Task<ShipmentResponse> UpdateShipmentAsync(string trackingNumber, UpdateShipmentRequest request)
	{
		await Task.Delay(SimulatedLatency);
		EnsureAdmin();
		EnsureRequired(
			("RecipientName", request.RecipientName),
			("RecipientPhone", request.RecipientPhone),
			("RecipientAddress", request.RecipientAddress),
			("RecipientCity", request.RecipientCity),
			("WeightKg", request.WeightKg?.ToString(CultureInfo.InvariantCulture)));
		var shipment = Find(trackingNumber);

		// Like the API's PUT: the recipient and the weight change; the
		// tracking number and the status do not.
		shipment.Recipient = new RecipientResponse
		{
			Name = request.RecipientName!,
			Phone = request.RecipientPhone!,
			Address = request.RecipientAddress!,
			City = request.RecipientCity!
		};
		shipment.WeightKg = request.WeightKg!.Value;
		return Copy(shipment);
	}

	public async Task<ShipmentResponse> ChangeStatusAsync(string trackingNumber, ShipmentStatus status)
	{
		await Task.Delay(SimulatedLatency);
		EnsureSignedIn();
		// The API allows a status change for the Courier role only, and a
		// staff sign-in is never a courier, so the API refuses every staff
		// member with 403 before it looks the shipment up. The stand-in gives
		// the same answer.
		throw Problem(403, "Forbidden", $"Changing the status of {trackingNumber} needs the Courier role.");
	}

	public async Task DeleteShipmentAsync(string trackingNumber)
	{
		await Task.Delay(SimulatedLatency);
		EnsureAdmin();
		var shipment = Find(trackingNumber);
		if (shipment.Status != ShipmentStatus.Created)
			throw Problem(409, "The shipment's current state refuses this request.",
				$"Shipment {shipment.TrackingNumber} is {shipment.Status} and can be deleted only while Created.");

		shipments.Remove(shipment);
		scans.Remove(shipment.TrackingNumber);
	}

	private void EnsureSignedIn()
	{
		if (signedInRole is null)
			throw Problem(401, "Unauthorized");
	}

	private void EnsureAdmin()
	{
		EnsureSignedIn();
		if (signedInRole != AdminRole)
			throw Problem(403, "Forbidden");
	}

	private ShipmentResponse Find(string trackingNumber) =>
		shipments.Find(shipment => string.Equals(shipment.TrackingNumber, trackingNumber?.Trim(), StringComparison.OrdinalIgnoreCase))
		?? throw Problem(404, "Shipment not found.", $"No shipment has tracking number {trackingNumber}.");

	private LatestScanResponse? LatestScanOf(string trackingNumber) =>
		scans[trackingNumber] is [.., var latest]
			? new LatestScanResponse
			{
				ScanType = (LatestScanType)(int)latest.ScanType,
				Location = latest.Location,
				ScannedAtUtc = latest.ScannedAtUtc
			}
			: null;

	// A new object for every answer, like a fresh API response, so a screen
	// that edits what it was given cannot change the stored data unsaved.
	private static ShipmentResponse Copy(ShipmentResponse shipment) =>
		new()
		{
			TrackingNumber = shipment.TrackingNumber,
			Recipient = new RecipientResponse
			{
				Name = shipment.Recipient.Name,
				Phone = shipment.Recipient.Phone,
				Address = shipment.Recipient.Address,
				City = shipment.Recipient.City
			},
			WeightKg = shipment.WeightKg,
			Status = shipment.Status,
			LatestScan = shipment.LatestScan
		};

	private static void EnsureRequired(params (string Field, string? Value)[] fields)
	{
		var missing = fields.Where(field => string.IsNullOrWhiteSpace(field.Value)).ToList();
		if (missing.Count == 0)
			return;

		var problem = new ValidationProblemDetails
		{
			Title = "One or more validation errors occurred.",
			Status = 400,
			Errors = missing.ToDictionary(
				field => field.Field,
				field => (ICollection<string>)[$"The {field.Field} field is required."])
		};
		throw new ApiException<ValidationProblemDetails>(
			problem.Title, 400, null, new Dictionary<string, IEnumerable<string>>(), problem, null);
	}

	private static ApiException<ProblemDetails> Problem(int status, string title, string? detail = null) =>
		new(title, status, null, new Dictionary<string, IEnumerable<string>>(),
			new ProblemDetails { Status = status, Title = title, Detail = detail }, null);
}
