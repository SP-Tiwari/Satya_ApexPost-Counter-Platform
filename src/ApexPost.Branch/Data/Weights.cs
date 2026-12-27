using System.Globalization;

namespace ApexPost.Branch.Data;

// Reads a weight typed in the shipment form or read from an import file. Only
// a sign, digits and one decimal separator are accepted. Thousands separators
// are not: with them, "1,5" would be read as 15 kg instead of being refused.
public static class Weights
{
	public static bool TryParse(string? text, CultureInfo culture, out decimal weight) =>
		decimal.TryParse(text?.Trim(), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, culture, out weight);
}
