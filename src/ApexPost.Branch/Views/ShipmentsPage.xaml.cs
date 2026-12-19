using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class ShipmentsPage : ContentPage
{
	private readonly ShipmentsViewModel viewModel;

	public ShipmentsPage(ShipmentsViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = this.viewModel = viewModel;
	}

	// Lifecycle only: each time the page appears (first visit, back from the
	// details page, or after a save or delete) the ViewModel reloads the list.
	protected override void OnAppearing()
	{
		base.OnAppearing();
		viewModel.LoadCommand.Execute(null);
	}
}
