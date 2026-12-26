using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class ShipmentDetailsPage : ContentPage
{
	// Created by the Shell for the "shipment-details" route, through the
	// service container, which supplies the ViewModel.
	public ShipmentDetailsPage(ShipmentDetailsViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = viewModel;
	}
}
