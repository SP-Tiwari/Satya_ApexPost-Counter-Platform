using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class ShipmentEditPage : ContentPage
{
	// Created by the Shell through the service container, which supplies the
	// ViewModel: for editing, by the "shipment-edit" route; for creating, as
	// the root page of the New Shipment flyout item.
	public ShipmentEditPage(ShipmentEditViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = viewModel;
	}
}
