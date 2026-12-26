using System.Text.RegularExpressions;

namespace ApexPost.Branch.Data;

// The API's tracking-number format, APX- and eight digits (such as
// APX-12345678), checked on the device before a scanned or typed value is
// used. The API still validates every request; this only stops an unrelated
// barcode or a typing slip from being looked up.
public static partial class TrackingNumbers
{
	// What staff type or a label holds, in the stored form: no surrounding
	// spaces, upper case.
	public static string Normalize(string? value) => value?.Trim().ToUpperInvariant() ?? string.Empty;

	public static bool IsValid(string? value) => value is not null && Format().IsMatch(value);

	[GeneratedRegex("^APX-[0-9]{8}$")]
	private static partial Regex Format();
}
