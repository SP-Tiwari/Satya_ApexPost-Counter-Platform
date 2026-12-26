using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class IntakePage : ContentPage
{
	// Created by the Shell for the "intake" route, through the service
	// container, which supplies the ViewModel.
	public IntakePage(IntakeViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = viewModel;
	}
}
