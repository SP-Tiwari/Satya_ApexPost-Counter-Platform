using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class ShipmentDetailsPage : ContentPage
{
	// Pushed with the selected shipment's ViewModel passed in through the
	// constructor.
	public ShipmentDetailsPage(ShipmentDetailsViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = viewModel;
	}
}
