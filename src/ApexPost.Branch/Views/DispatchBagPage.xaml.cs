using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class DispatchBagPage : ContentPage
{
	// Created by the Shell for the "dispatch-bag" route, through the service
	// container, which supplies the ViewModel.
	public DispatchBagPage(DispatchBagViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = viewModel;
	}
}
