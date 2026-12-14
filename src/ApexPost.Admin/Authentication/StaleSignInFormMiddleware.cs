using Microsoft.AspNetCore.Antiforgery;
using Microsoft.Extensions.Options;

namespace ApexPost.Admin.Authentication;

/// <summary>
/// Turns a stale sign-in form into a fresh start instead of a bare 400. An
/// antiforgery token belongs to the user the form was rendered for, so a
/// sign-in page left open while the user signed in in another tab, or kept
/// from before the session ended, fails validation when it is submitted.
/// <para>
/// The sign-in is never run with an invalid token, and the form is never read:
/// this middleware answers before the page does, with a 303 redirect (a GET),
/// and does nothing else. It applies only when the post carries the panel's
/// antiforgery cookie. That cookie is SameSite=Strict, so the browser sends it
/// only with posts made from the panel's own pages; a forged cross-site post
/// never has it and still gets the usual 400. A user who is already signed in
/// goes on to the page they asked for; anyone else is shown the sign-in page
/// again with a notice. The return address is checked by
/// <see cref="StaffSession.SafeReturnUrl"/>, so this is not an open redirect.
/// </para>
/// </summary>
/// <param name="next">The rest of the pipeline.</param>
/// <param name="antiforgeryOptions">Where the antiforgery cookie's name comes from.</param>
public sealed class StaleSignInFormMiddleware(RequestDelegate next, IOptions<AntiforgeryOptions> antiforgeryOptions)
{
	/// <summary>The sign-in page's address.</summary>
	public const string SignInPath = "/login";

	/// <summary>The reason shown on the sign-in page after a stale form.</summary>
	public const string FormExpiredReason = "form-expired";

	/// <summary>Redirects a stale sign-in post; passes everything else on.</summary>
	/// <param name="context">The request. Runs after the antiforgery middleware.</param>
	public Task InvokeAsync(HttpContext context)
	{
		ArgumentNullException.ThrowIfNull(context);
		if (!IsStaleSignInForm(context))
			return next(context);

		var returnUrl = StaffSession.SafeReturnUrl(context.Request.Query["ReturnUrl"].FirstOrDefault());
		var target = context.User.Identity?.IsAuthenticated == true
			? returnUrl
			: $"{SignInPath}?reason={FormExpiredReason}&ReturnUrl={Uri.EscapeDataString(returnUrl)}";
		context.Response.StatusCode = StatusCodes.Status303SeeOther;
		context.Response.Headers.Location = target;
		return Task.CompletedTask;
	}

	// A sign-in post from one of the panel's own pages whose token
	// UseAntiforgery refused.
	private bool IsStaleSignInForm(HttpContext context) =>
		HttpMethods.IsPost(context.Request.Method)
		&& context.Request.Path.Equals(SignInPath, StringComparison.OrdinalIgnoreCase)
		&& context.Features.Get<IAntiforgeryValidationFeature>() is { IsValid: false }
		&& antiforgeryOptions.Value.Cookie.Name is { } cookieName
		&& context.Request.Cookies.ContainsKey(cookieName);
}
