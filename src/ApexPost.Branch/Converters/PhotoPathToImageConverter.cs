using System.Globalization;

namespace ApexPost.Branch.Converters;

// A saved photo's file path (an intake photo under the app's data folder,
// UC2) as an image source; nothing when there is no photo or the file is gone.
public sealed class PhotoPathToImageConverter : IValueConverter
{
	public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
		value is string path && File.Exists(path) ? ImageSource.FromFile(path) : null;

	// Display only.
	public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
		throw new NotSupportedException();
}
