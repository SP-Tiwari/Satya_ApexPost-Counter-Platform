namespace ApexPost.Branch;

// The one place that holds the API base address. Each platform reaches the
// API on the developer's PC by a different address, so the compiler picks
// the value for the platform being built (multi-targeting with #if):
//   Windows: the API's HTTPS address; Windows trusts the ASP.NET Core
//            development certificate.
//   Android emulator: 10.0.2.2 is the emulator's alias for the PC's
//            localhost. The emulator does not trust the development
//            certificate, so it uses the API's plain HTTP port, in
//            Development only (see README, "ApexPost Branch App").
public static class ApiEndpoints
{
#if ANDROID
	public const string BaseAddress = "http://10.0.2.2:5280/";
#else
	public const string BaseAddress = "https://localhost:7280/";
#endif
}
