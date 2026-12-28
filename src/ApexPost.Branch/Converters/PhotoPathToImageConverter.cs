using System.Globalization;

namespace ApexPost.Branch.Converters;

// A saved photo's file path (an intake photo under the app's data folder,
// UC2) as an image source. When there is no photo, or the file is gone, it
// shows the placeholder image (Resources/Images/photo_placeholder.svg, which
// the build turns into photo_placeholder.png on each platform).
public sealed class PhotoPathToImageConverter : IValueConverter
{
	private const string Placeholder = "photo_placeholder.png";

	public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
		value is string path && File.Exists(path) ? ImageSource.FromFile(path) : ImageSource.FromFile(Placeholder);

	// Display only.
	public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
		throw new NotSupportedException();
}
