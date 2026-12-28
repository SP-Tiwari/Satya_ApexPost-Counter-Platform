using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class ScannerPage : ContentPage
{
	// Created by the Shell for the "scanner" route, through the service
	// container, which supplies the ViewModel.
	public ScannerPage(ScannerViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = viewModel;
	}
}
