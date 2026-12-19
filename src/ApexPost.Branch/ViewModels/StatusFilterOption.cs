using ApexPost.Branch.Converters;
using ApexPost.Branch.Mvvm;
using ApexPost.Client;

namespace ApexPost.Branch.ViewModels;

// One status filter chip on the shipments list: "All" (no status) or one of
// the API's statuses. IsSelected changes, so the chip is an ObservableObject
// and the selected chip is filled by a DataTrigger in the XAML.
public sealed class StatusFilterOption(ShipmentStatus? status) : ObservableObject
{
	private bool isSelected;

	public ShipmentStatus? Status { get; } = status;

	public string Text { get; } = status is { } value ? EnumToTextConverter.TextFor(value) : "All";

	public Color Color { get; } = status is { } value ? StatusToColorConverter.ColorFor(value) : Colors.SlateGray;

	public bool IsSelected { get => isSelected; set => SetProperty(ref isSelected, value); }
}
