using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class LabelPage : ContentPage
{
	// Created by the Shell for the "label" route, through the service
	// container, which supplies the ViewModel.
	public LabelPage(LabelViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = viewModel;
	}
}
