using ApexPost.Branch.Converters;
using ApexPost.Client;

namespace ApexPost.Branch.Controls;

public partial class StatusBadge : ContentView
{
	// A bindable property: it can be set from a {Binding}, and the badge
	// redraws itself whenever the bound status changes.
	public static readonly BindableProperty StatusProperty = BindableProperty.Create(
		nameof(Status),
		typeof(ShipmentStatus),
		typeof(StatusBadge),
		ShipmentStatus.Created,
		propertyChanged: (bindable, _, newValue) => ((StatusBadge)bindable).Show((ShipmentStatus)newValue));

	public StatusBadge()
	{
		InitializeComponent();
		Show(Status);
	}

	public ShipmentStatus Status
	{
		get => (ShipmentStatus)GetValue(StatusProperty);
		set => SetValue(StatusProperty, value);
	}

	// Purely visual: the badge's own colour and text for the status.
	private void Show(ShipmentStatus status)
	{
		BadgeBorder.BackgroundColor = StatusToColorConverter.ColorFor(status);
		BadgeLabel.Text = EnumToTextConverter.TextFor(status);
	}
}
