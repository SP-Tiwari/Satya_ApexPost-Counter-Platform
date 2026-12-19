using System.Net;
using ApexPost.Client;

namespace ApexPost.Branch.Data;

// Turns what a data service throws into a message staff can understand, as the
// assignment's error table asks. Both data services throw the typed client's
// ApiException, so one translation serves both. Field errors from a 400 are
// keyed by the API's field name (for example "RecipientPhone"), so a screen
// can show each message next to its own field.
public sealed record ApiError(int? Status, string Message, IReadOnlyDictionary<string, string> FieldErrors)
{
	public const string SessionExpiredMessage = "Session expired. Please sign in again.";

	private static readonly IReadOnlyDictionary<string, string> NoFieldErrors = new Dictionary<string, string>();

	// A 401 on any call but the sign-in itself: the session has ended.
	public bool IsSessionExpired => Status == 401;

	// No answer from the server at all: the screen offers a retry.
	public bool IsNetworkFailure => Status is null;

	public string? FieldError(string field) => FieldErrors.GetValueOrDefault(field);

	public static ApiError From(Exception exception) => exception switch
	{
		ApiException<ValidationProblemDetails> validation => new ApiError(
			400,
			"Please correct the highlighted fields.",
			FieldErrorsOf(validation.Result)),
		ApiException<ProblemDetails> problem => new ApiError(
			problem.StatusCode,
			MessageFor(problem.StatusCode, problem.Result?.Title, problem.Result?.Detail),
			NoFieldErrors),
		ApiException other => new ApiError(other.StatusCode, MessageFor(other.StatusCode, null, null), NoFieldErrors),
		// No answer: Windows reports HttpRequestException; Android's handler
		// reports a lost connection as WebException (a Java SocketException
		// inside); a timeout is TaskCanceledException on both.
		HttpRequestException or WebException or TaskCanceledException => new ApiError(null, "Can't reach the server.", NoFieldErrors),
		_ => new ApiError(0, "Something went wrong. Please try again.", NoFieldErrors)
	};

	private static string MessageFor(int status, string? title, string? detail) => status switch
	{
		401 => SessionExpiredMessage,
		403 => "You don't have permission.",
		404 => "Shipment not found.",
		// The conflict message from ProblemDetails, as the assignment asks.
		409 => detail ?? title ?? "The shipment's current state refuses this request.",
		429 => "Too many attempts. Please wait a minute and try again.",
		>= 500 => "The server could not complete the request. Please try again later.",
		_ => detail ?? title ?? "The request was not accepted."
	};

	// The API's keys are its property names; a malformed JSON value comes back
	// as "$.weightKg". Both are reduced to the plain name, ignoring case.
	private static Dictionary<string, string> FieldErrorsOf(ValidationProblemDetails? problem)
	{
		var errors = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		foreach (var (key, messages) in problem?.Errors ?? new Dictionary<string, ICollection<string>>())
		{
			var field = key.StartsWith("$.", StringComparison.Ordinal) ? key[2..] : key;
			errors[field] = string.Join(" ", messages);
		}
		return errors;
	}
}
