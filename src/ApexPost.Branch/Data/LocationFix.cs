namespace ApexPost.Branch.Data;

// One GPS fix for "Mark received here" (UC2) and the branch finder (UC6), on
// Android, at medium accuracy (decision D3, see WEEK9-DESIGN.md).
//
// The phone gets 10 seconds to find a position (Timeout). When they pass, MAUI
// can return the phone's last known position, however old it is. The intake
// records where a parcel was received, so a position more than 30 seconds old
// (MaxAge) is not used.
public static class LocationFix
{
	public static readonly GeolocationAccuracy Accuracy = GeolocationAccuracy.Medium;

	public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

	public static readonly TimeSpan MaxAge = TimeSpan.FromSeconds(30);

	// A satellite position carries the satellites' time, so it can look slightly
	// in the future when the phone's clock is slow. Up to 5 seconds is accepted.
	private static readonly TimeSpan MaxClockDifference = TimeSpan.FromSeconds(5);

	// Null when no current fix arrived within the timeout.
	public static async Task<Location?> GetAsync()
	{
		var fix = await Geolocation.Default.GetLocationAsync(new GeolocationRequest(Accuracy, Timeout));
		return fix is not null && IsCurrent(fix) ? fix : null;
	}

	// From 5 seconds in the future to 30 seconds old, both included. A position
	// without a valid time has the year 1970, so it is refused as too old.
	private static bool IsCurrent(Location fix)
	{
		var age = DateTimeOffset.UtcNow - fix.Timestamp;
		return age >= -MaxClockDifference && age <= MaxAge;
	}

	public static string NoFixMessage =>
		$"No current location within {Timeout.TotalSeconds:0} seconds.";
}
