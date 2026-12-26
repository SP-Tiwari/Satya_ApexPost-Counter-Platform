namespace ApexPost.Branch.Data;

// One GPS fix for "Mark received here" (UC2) and the branch finder (UC6), on
// Android. The accuracy and timeout are placeholders until the owner's own
// measurements on the phone decide them (decision D3, see WEEK9-DESIGN.md);
// the last known location is not used.
public static class LocationFix
{
	public static readonly GeolocationAccuracy Accuracy = GeolocationAccuracy.Medium;

	public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

	// Null when no fix arrived within the timeout.
	public static Task<Location?> GetAsync() =>
		Geolocation.Default.GetLocationAsync(new GeolocationRequest(Accuracy, Timeout));

	public static string Describe(Location fix) =>
		$"{fix.Latitude:F6}, {fix.Longitude:F6} · ±{fix.Accuracy:F0} m · {fix.Timestamp.ToLocalTime():T}";

	public static string NoFixMessage =>
		$"No location fix within {Timeout.TotalSeconds:0} seconds.";
}
