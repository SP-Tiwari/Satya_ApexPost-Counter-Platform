using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components;

namespace ApexPost.Admin.Authentication;

/// <summary>
/// Ends the session when the API answers 401: the access token has expired or
/// is no longer accepted, so nothing more can be done with it. A static page
/// still has its HTTP request, so the cookie is removed at once; an interactive
/// component has no request, so it reloads the sign-in page, where the expired
/// cookie is refused (<see cref="StaffSessionValidation"/>). Either way the user
/// lands on the sign-in page with a "session expired" notice and is returned to
/// the page they were on after signing in again.
/// </summary>
public static class StaffSession
{
	/// <summary>Signs out (when possible) and goes to the sign-in page.</summary>
	/// <param name="httpContext">The request of a static render, or null in a circuit.</param>
	/// <param name="navigation">The navigation manager.</param>
	public static async Task EndExpiredAsync(HttpContext? httpContext, NavigationManager navigation)
	{
		ArgumentNullException.ThrowIfNull(navigation);
		if (httpContext is not null && !httpContext.Response.HasStarted)
			await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme).ConfigureAwait(false);

		var returnUrl = $"/{navigation.ToBaseRelativePath(navigation.Uri)}";
		navigation.NavigateTo(
			$"login?reason=expired&ReturnUrl={Uri.EscapeDataString(returnUrl)}",
			forceLoad: httpContext is null);
	}

	/// <summary>
	/// The address to go to after signing in: the requested page when it is a
	/// path on this site, otherwise the dashboard. An absolute or
	/// protocol-relative address (such as https://other.example or
	/// //other.example) is never followed, so the sign-in cannot be used as an
	/// open redirect.
	/// </summary>
	/// <param name="returnUrl">The ReturnUrl query value.</param>
	public static string SafeReturnUrl(string? returnUrl) =>
		!string.IsNullOrEmpty(returnUrl)
		&& returnUrl[0] == '/'
		&& (returnUrl.Length == 1 || (returnUrl[1] != '/' && returnUrl[1] != '\\'))
		&& !returnUrl.Contains("://", StringComparison.Ordinal)
			? returnUrl
			: "/";
}
