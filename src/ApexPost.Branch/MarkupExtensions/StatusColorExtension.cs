using ApexPost.Client;

namespace ApexPost.Branch.MarkupExtensions;

// A custom markup extension: the badge colour of a status written in XAML,
// for example the colour of the fixed "Delivered" filter chip:
//   BackgroundColor="{markup:StatusColor Delivered}"
// A converter turns a bound, changing value into a colour; this extension is
// for a value known when the XAML is written. Both use the same colour table.
[ContentProperty(nameof(Status))]
[AcceptEmptyServiceProvider]
public sealed class StatusColorExtension : IMarkupExtension<Color>
{
	public ShipmentStatus Status { get; set; }

	public Color ProvideValue(IServiceProvider serviceProvider) =>
		Converters.StatusToColorConverter.ColorFor(Status);

	object IMarkupExtension.ProvideValue(IServiceProvider serviceProvider) =>
		ProvideValue(serviceProvider);
}
