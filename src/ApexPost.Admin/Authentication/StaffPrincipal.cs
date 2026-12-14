using System.Globalization;
using System.Security.Claims;
using ApexPost.Client;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace ApexPost.Admin.Authentication;

/// <summary>
/// The signed-in member of staff, as the admin panel's cookie holds them: the
/// identity the API returned at sign-in and the API access token itself. The
/// cookie is encrypted and HttpOnly, so the token never reaches the browser's
/// JavaScript; the panel reads it on the server to call the API.
/// </summary>
public static class StaffPrincipal
{
	/// <summary>The staff ID (the token's subject).</summary>
	public const string StaffIdClaim = "sub";

	/// <summary>The staff member's name.</summary>
	public const string NameClaim = "name";

	/// <summary>The API role: <see cref="AdminRole"/> or <see cref="StaffRole"/>.</summary>
	public const string RoleClaim = "role";

	/// <summary>The role at the counter, such as BranchManager, for display.</summary>
	public const string StaffRoleClaim = "staffRole";

	/// <summary>The API access token. Kept only inside the encrypted cookie.</summary>
	public const string AccessTokenClaim = "access_token";

	/// <summary>When the access token expires, as an ISO 8601 UTC time.</summary>
	public const string AccessTokenExpiresClaim = "access_token_expires";

	/// <summary>The API's administrator role: may create, edit and delete shipments.</summary>
	public const string AdminRole = "Admin";

	/// <summary>The API's role for other staff: read-only.</summary>
	public const string StaffRole = "Staff";

	/// <summary>The principal for a successful sign-in.</summary>
	/// <param name="token">The API's sign-in response.</param>
	public static ClaimsPrincipal Create(StaffTokenResponse token)
	{
		ArgumentNullException.ThrowIfNull(token);
		var identity = new ClaimsIdentity(
			[
				new Claim(StaffIdClaim, token.StaffId),
				new Claim(NameClaim, token.Name),
				new Claim(RoleClaim, token.Role),
				new Claim(StaffRoleClaim, token.StaffRole),
				new Claim(AccessTokenClaim, token.AccessToken),
				new Claim(AccessTokenExpiresClaim, token.ExpiresAtUtc.UtcDateTime.ToString("O", CultureInfo.InvariantCulture))
			],
			CookieAuthenticationDefaults.AuthenticationScheme,
			NameClaim,
			RoleClaim);
		return new ClaimsPrincipal(identity);
	}

	/// <summary>The API access token, or null when the user is not signed in.</summary>
	public static string? AccessToken(this ClaimsPrincipal user) =>
		user.Identity?.IsAuthenticated == true ? user.FindFirst(AccessTokenClaim)?.Value : null;

	/// <summary>
	/// True when the access token has expired, or the principal carries no
	/// readable expiry. The API would refuse the token, so the session is over.
	/// </summary>
	public static bool HasExpiredToken(this ClaimsPrincipal user, DateTimeOffset now) =>
		!DateTimeOffset.TryParse(
			user.FindFirst(AccessTokenExpiresClaim)?.Value,
			CultureInfo.InvariantCulture,
			DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
			out var expires)
		|| expires <= now;
}
