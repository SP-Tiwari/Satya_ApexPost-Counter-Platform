using System.Globalization;

namespace ApexPost.Branch.Converters;

// A location as staff read coordinates: "18.5204° N, 73.8567° E", with N/S and
// E/W instead of a minus sign. Used for an intake's GPS fix (UC2) and a
// branch's position (UC6). Nothing when there is no location.
public sealed class CoordinatesConverter : IValueConverter
{
	public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
	{
		if (value is not Location location)
			return string.Empty;

		var latitude = string.Format(culture, "{0:0.0000}° {1}", Math.Abs(location.Latitude), location.Latitude >= 0 ? "N" : "S");
		var longitude = string.Format(culture, "{0:0.0000}° {1}", Math.Abs(location.Longitude), location.Longitude >= 0 ? "E" : "W");
		return $"{latitude}, {longitude}";
	}

	// Display only.
	public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
		throw new NotSupportedException();
}
