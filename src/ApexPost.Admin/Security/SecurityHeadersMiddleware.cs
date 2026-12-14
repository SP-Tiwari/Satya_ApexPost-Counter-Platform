namespace ApexPost.Admin.Security;

/// <summary>
/// Browser security headers on every admin panel response. The Content
/// Security Policy allows scripts, styles, images and connections (including
/// the Interactive Server WebSocket) from the panel's own origin only, so an
/// injected inline script cannot run; the panel renders no inline script (it
/// has no import map) and no inline style. Framing is refused, and form posts
/// may only go to the panel itself.
/// </summary>
/// <param name="next">The rest of the pipeline.</param>
public sealed class SecurityHeadersMiddleware(RequestDelegate next)
{
	/// <summary>The policy sent in Content-Security-Policy.</summary>
	public const string ContentSecurityPolicy =
		"default-src 'self'; script-src 'self'; style-src 'self'; img-src 'self' data:; " +
		"connect-src 'self'; frame-ancestors 'none'; base-uri 'self'; form-action 'self'; object-src 'none'";

	/// <summary>Adds the headers just before the response starts.</summary>
	/// <param name="context">The request.</param>
	public Task InvokeAsync(HttpContext context)
	{
		ArgumentNullException.ThrowIfNull(context);
		context.Response.OnStarting(() =>
		{
			var headers = context.Response.Headers;
			headers.XContentTypeOptions = "nosniff";
			headers.XFrameOptions = "DENY";
			headers["Referrer-Policy"] = "no-referrer";
			headers.ContentSecurityPolicy = ContentSecurityPolicy;
			return Task.CompletedTask;
		});
		return next(context);
	}
}
