using System.Globalization;

namespace ApexPost.Branch.Converters;

// How full the dispatch bag is (0 to 1, UC3) as the counter's colour: green
// with room to spare, amber from 80 %, red when full. The colours are the
// status colours in Resources/Styles/Colors.xaml, the same in both themes.
public sealed class BagFillToColorConverter : IValueConverter
{
	private const double NearlyFull = 0.8;

	public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
	{
		var ratio = value is double fill ? fill : 0;
		var key = ratio >= 1 ? "ErrorColor"
			: ratio >= NearlyFull ? "StatusOutForDeliveryColor"
			: "StatusDeliveredColor";
		return Application.Current?.Resources.TryGetValue(key, out var color) == true && color is Color found
			? found
			: Colors.Gray;
	}

	// Display only.
	public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
		throw new NotSupportedException();
}
