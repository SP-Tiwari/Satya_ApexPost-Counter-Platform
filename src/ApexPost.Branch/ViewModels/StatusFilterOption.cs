using ApexPost.Branch.Converters;
using ApexPost.Client;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ApexPost.Branch.ViewModels;

// One status filter chip on the shipments list: "All" (no status) or one of
// the API's statuses. IsSelected changes, so the chip is an ObservableObject
// and the selected chip is filled by a DataTrigger in the XAML.
public sealed partial class StatusFilterOption(ShipmentStatus? status) : ObservableObject
{
	public ShipmentStatus? Status { get; } = status;

	public string Text { get; } = status is { } value ? EnumToTextConverter.TextFor(value) : "All";

	public Color Color { get; } = status is { } value ? StatusToColorConverter.ColorFor(value) : Colors.SlateGray;

	[ObservableProperty]
	public partial bool IsSelected { get; set; }
}
