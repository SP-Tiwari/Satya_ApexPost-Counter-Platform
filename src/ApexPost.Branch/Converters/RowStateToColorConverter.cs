using System.Globalization;
using ApexPost.Branch.Data;

namespace ApexPost.Branch.Converters;

// A CSV import row's state (UC5) as the colour of its state text: green when
// created, red when invalid or refused, the in-transit purple while sending,
// grey when not sent, navy when ready. Colours from Resources/Styles/Colors.xaml.
public sealed class RowStateToColorConverter : IValueConverter
{
	public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
	{
		var key = value switch
		{
			ImportRowState.Created => "StatusDeliveredColor",
			ImportRowState.Invalid or ImportRowState.Refused => "ErrorColor",
			ImportRowState.Sending => "StatusInTransitColor",
			ImportRowState.NotSent => "StatusCreatedColor",
			_ => "Primary"
		};
		return Application.Current?.Resources.TryGetValue(key, out var color) == true && color is Color found
			? found
			: Colors.Gray;
	}

	// Display only.
	public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
		throw new NotSupportedException();
}
