using System.Globalization;
using ApexPost.Client;

namespace ApexPost.Branch.Converters;

// Turns a shipment status into its badge colour for a {Binding}, for example
// BackgroundColor="{Binding Status, Converter={StaticResource StatusToColor}}".
// The colours live in Resources/Styles/Colors.xaml as "Status<Name>Color".
public sealed class StatusToColorConverter : IValueConverter
{
	private static readonly Color Fallback = Colors.Gray;

	public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
		value is ShipmentStatus status ? ColorFor(status) : Fallback;

	// Display only: a colour is never turned back into a status.
	public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
		throw new NotSupportedException();

	// Shared with the StatusColor markup extension, so a bound status and a
	// status written in XAML get the same colour.
	public static Color ColorFor(ShipmentStatus status) =>
		Application.Current?.Resources.TryGetValue($"Status{status}Color", out var color) == true && color is Color found
			? found
			: Fallback;
}
