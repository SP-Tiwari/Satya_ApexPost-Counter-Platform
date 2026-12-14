using System.Net;
using ApexPost.Client;

namespace ApexPost.Admin.ApiErrors;

/// <summary>
/// A failed API call, in the form the pages show it. The generated client
/// throws <c>ApiException&lt;ValidationProblemDetails&gt;</c> for 400,
/// <c>ApiException&lt;ProblemDetails&gt;</c> for the other documented errors and a
/// plain <c>ApiException</c> otherwise; a network failure is an
/// <see cref="HttpRequestException"/>, and the client's own timeout a
/// <see cref="TaskCanceledException"/>.
/// </summary>
/// <param name="Status">The HTTP status, or 503 when the API could not be reached.</param>
/// <param name="Message">What the user is told.</param>
/// <param name="FieldErrors">Validation messages by request field (400 only).</param>
public sealed record ApiProblem(int Status, string Message, IReadOnlyDictionary<string, string[]> FieldErrors)
{
	private static readonly IReadOnlyDictionary<string, string[]> NoFieldErrors = new Dictionary<string, string[]>();

	/// <summary>True when the API refused the access token: the session is over.</summary>
	public bool IsUnauthorized => Status == (int)HttpStatusCode.Unauthorized;

	/// <summary>True for a 404.</summary>
	public bool IsNotFound => Status == (int)HttpStatusCode.NotFound;

	/// <summary>
	/// The problem for an exception from the API client, or null when the
	/// exception is not an API failure (it is then left to propagate).
	/// </summary>
	/// <param name="exception">The exception thrown by the client.</param>
	public static ApiProblem? From(Exception exception) => exception switch
	{
		ApiException<ValidationProblemDetails> validation => new ApiProblem(
			validation.StatusCode,
			"Please correct the highlighted fields.",
			validation.Result?.Errors?.ToDictionary(
				error => error.Key,
				error => error.Value.ToArray(),
				StringComparer.OrdinalIgnoreCase) ?? NoFieldErrors),
		ApiException<ProblemDetails> problem => new ApiProblem(
			problem.StatusCode, MessageFor(problem.StatusCode, problem.Result?.Title, problem.Result?.Detail), NoFieldErrors),
		ApiException other => new ApiProblem(other.StatusCode, MessageFor(other.StatusCode, null, null), NoFieldErrors),
		HttpRequestException or TaskCanceledException => new ApiProblem(
			(int)HttpStatusCode.ServiceUnavailable,
			"The ApexPost API cannot be reached at the moment. Please try again shortly.",
			NoFieldErrors),
		_ => null
	};

	// The API's own title and detail are shown for the errors a user can act
	// on. A server error's detail can hold exception text (in Development), so
	// it is never shown.
	private static string MessageFor(int status, string? title, string? detail) => status switch
	{
		401 => "Your session has expired. Please sign in again.",
		403 => "You do not have permission to do this. Only administrators can create, edit or delete shipments.",
		404 => detail ?? title ?? "The shipment was not found.",
		409 => detail ?? title ?? "The change conflicts with the shipment's current state. Reload it and try again.",
		429 => title ?? "Too many attempts. Please try again later.",
		>= 400 and < 500 => Join(title, detail) ?? "The request was not accepted.",
		_ => "The ApexPost API could not complete the request. Please try again later."
	};

	private static string? Join(string? title, string? detail) =>
		(title, detail) switch
		{
			(null, null) => null,
			(not null, null) => title,
			(null, not null) => detail,
			_ => $"{title} {detail}"
		};
}
