using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class ShipmentEditPage : ContentPage
{
	// For editing, pushed with the shipment's ViewModel passed in through the
	// constructor; for creating, the root page of the New Shipment flyout item.
	public ShipmentEditPage(ShipmentEditViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = viewModel;
	}
}
