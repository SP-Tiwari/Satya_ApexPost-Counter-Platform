using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class DayReportPage : ContentPage
{
	// Created by the Shell for the "day-report" route, through the service
	// container, which supplies the ViewModel.
	public DayReportPage(DayReportViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = viewModel;
	}
}
