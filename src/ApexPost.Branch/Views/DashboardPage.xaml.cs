using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class DashboardPage : ContentPage
{
	private readonly DashboardViewModel viewModel;

	public DashboardPage(DashboardViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = this.viewModel = viewModel;
	}

	// Lifecycle only: each time the page appears, the ViewModel reloads the
	// counts, so they are current after a shipment is created or deleted.
	protected override void OnAppearing()
	{
		base.OnAppearing();
		viewModel.LoadCommand.Execute(null);
	}
}
