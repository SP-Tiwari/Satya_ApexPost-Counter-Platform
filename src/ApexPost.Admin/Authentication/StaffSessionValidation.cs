using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace ApexPost.Admin.Authentication;

/// <summary>
/// Ends the session when the API access token inside the cookie has expired.
/// Runs on every request that carries the cookie, so an expired session is
/// signed out and redirected to the sign-in page before any page calls the API.
/// The cookie's own expiry is the token's expiry too (set at sign-in); this
/// check also covers a cookie replayed after that time.
/// </summary>
public static class StaffSessionValidation
{
	/// <summary>The cookie handler's OnValidatePrincipal event.</summary>
	/// <param name="context">The cookie being validated.</param>
	public static async Task ValidatePrincipalAsync(CookieValidatePrincipalContext context)
	{
		ArgumentNullException.ThrowIfNull(context);
		var now = context.HttpContext.RequestServices.GetRequiredService<TimeProvider>().GetUtcNow();
		if (context.Principal is null || context.Principal.HasExpiredToken(now))
		{
			context.RejectPrincipal();
			await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme).ConfigureAwait(false);
		}
	}
}
