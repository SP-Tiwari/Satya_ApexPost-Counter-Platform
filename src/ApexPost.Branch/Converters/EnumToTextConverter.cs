using System.Globalization;
using System.Text;

namespace ApexPost.Branch.Converters;

// Shows an API enum name as words: "OutForDelivery" becomes "Out for delivery",
// "InTransit" becomes "In transit". Used for shipment statuses and scan types,
// for example Text="{Binding ScanType, Converter={StaticResource EnumToText}}".
public sealed class EnumToTextConverter : IValueConverter
{
	public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
		value is Enum name ? TextFor(name) : value;

	// Display only: the text is never turned back into the enum.
	public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
		throw new NotSupportedException();

	public static string TextFor(Enum value)
	{
		var name = value.ToString();
		var text = new StringBuilder(name.Length + 4);
		for (var i = 0; i < name.Length; i++)
		{
			if (i > 0 && char.IsUpper(name[i]))
				text.Append(' ').Append(char.ToLowerInvariant(name[i]));
			else
				text.Append(name[i]);
		}
		return text.ToString();
	}
}
