using System.Globalization;

namespace ApexPost.Branch.Converters;

// True when a text has content. Shows a message label only when there is a
// message, for example IsVisible="{Binding ErrorMessage, Converter={StaticResource IsNotEmpty}}".
public sealed class IsNotEmptyConverter : IValueConverter
{
	public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
		value is string text && !string.IsNullOrWhiteSpace(text);

	public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
		throw new NotSupportedException();
}
