using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class ShipmentsPage : ContentPage
{
	public ShipmentsPage(ShipmentsViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = viewModel;
	}
}
