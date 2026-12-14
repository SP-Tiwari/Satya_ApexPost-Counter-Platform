using Microsoft.AspNetCore.Diagnostics;

namespace ApexPost.Admin.Components;

/// <summary>
/// Sets the HTTP status of a statically rendered page that shows its own
/// message for an error, such as "No shipment has tracking number …" (404) or a
/// refused change (409). The page's message is kept: the status code pages
/// middleware, which replaces a bare error response with the generic Not Found
/// page, is switched off for this response. In an interactive circuit there is
/// no response, and nothing is changed.
/// </summary>
public static class PageStatus
{
	/// <summary>Sets the status of the current response.</summary>
	/// <param name="httpContext">The request of a static render, or null in a circuit.</param>
	/// <param name="status">The status code.</param>
	public static void Set(HttpContext? httpContext, int status)
	{
		if (httpContext is null || httpContext.Response.HasStarted)
			return;
		if (httpContext.Features.Get<IStatusCodePagesFeature>() is { } statusCodePages)
			statusCodePages.Enabled = false;
		httpContext.Response.StatusCode = status;
	}
}
