using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class ShipmentDetailsPage : ContentPage
{
	private readonly ShipmentDetailsViewModel viewModel;

	// Pushed with the selected shipment's ViewModel passed in through the
	// constructor.
	public ShipmentDetailsPage(ShipmentDetailsViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = this.viewModel = viewModel;
	}

	// Lifecycle only: each time the page appears (first visit, or back from
	// the edit page) the ViewModel reads the shipment and its scans again.
	protected override void OnAppearing()
	{
		base.OnAppearing();
		viewModel.LoadCommand.Execute(null);
	}
}
