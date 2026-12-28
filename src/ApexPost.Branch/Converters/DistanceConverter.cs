using System.Globalization;

namespace ApexPost.Branch.Converters;

// A distance in kilometres (from Location.CalculateDistance, UC6) as text
// staff read at a glance: "850 m" under a kilometre, "3.2 km" under a
// hundred, "148 km" beyond.
public sealed class DistanceConverter : IValueConverter
{
	public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
	{
		// NaN: no reference point yet (Windows, before a city is chosen).
		if (value is not double kilometres || double.IsNaN(kilometres))
			return string.Empty;

		return kilometres switch
		{
			< 1 => string.Format(culture, "{0:0} m", kilometres * 1000),
			< 100 => string.Format(culture, "{0:0.0} km", kilometres),
			_ => string.Format(culture, "{0:0} km", kilometres)
		};
	}

	// Display only.
	public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
		throw new NotSupportedException();
}
