using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class BranchDetailsPage : ContentPage
{
	// Created by the Shell for the "branch-details" route, through the service
	// container, which supplies the ViewModel.
	public BranchDetailsPage(BranchDetailsViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = viewModel;
	}
}
