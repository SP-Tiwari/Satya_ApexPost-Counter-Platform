namespace ApexPost.Branch;

// The one place that holds the API base address. Each platform reaches the
// API on the developer's PC by a different address, so the compiler picks
// the value for the platform being built (multi-targeting with #if):
//   Windows: the API's HTTPS address; Windows trusts the ASP.NET Core
//            development certificate.
//   Android (a phone over USB, or the emulator): 127.0.0.1 on the device,
//            forwarded to the PC's port 5280 by "adb reverse tcp:5280
//            tcp:5280". A phone cannot reach the PC's localhost any other
//            way without network changes, and the same command works for the
//            emulator. The device does not trust the development
//            certificate, so it uses the API's plain HTTP port, in
//            Development only (see README, "ApexPost Branch App").
public static class ApiEndpoints
{
#if ANDROID
	public const string BaseAddress = "http://127.0.0.1:5280/";
#else
	public const string BaseAddress = "https://localhost:7280/";
#endif
}
