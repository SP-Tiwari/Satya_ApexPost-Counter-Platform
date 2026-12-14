using System.Text.RegularExpressions;

namespace ApexPost.Admin.Shipments;

/// <summary>
/// The tracking number format, APX- followed by eight digits, the same rule as
/// the API's route constraint. A page checks a tracking number from its URL
/// before calling the API, so a value such as "../x" never becomes part of an
/// API request path; anything else is simply "not found".
/// </summary>
public static partial class TrackingNumbers
{
	/// <summary>True for APX- followed by eight digits.</summary>
	/// <param name="value">The value from the URL.</param>
	public static bool IsValid(string? value) => value is not null && Pattern().IsMatch(value);

	[GeneratedRegex(@"^APX-[0-9]{8}$", RegexOptions.CultureInvariant)]
	private static partial Regex Pattern();
}
