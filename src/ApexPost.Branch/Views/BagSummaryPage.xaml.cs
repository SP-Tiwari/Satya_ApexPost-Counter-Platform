using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class BagSummaryPage : ContentPage
{
	// Created by the Shell for the "bag-summary" route, through the service
	// container, which supplies the ViewModel.
	public BagSummaryPage(BagSummaryViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = viewModel;
	}
}
