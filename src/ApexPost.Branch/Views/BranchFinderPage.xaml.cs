using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class BranchFinderPage : ContentPage
{
	// Created by the Shell for the "branch-finder" route, through the service
	// container, which supplies the ViewModel.
	public BranchFinderPage(BranchFinderViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = viewModel;
	}
}
