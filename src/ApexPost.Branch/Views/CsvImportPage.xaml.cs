using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class CsvImportPage : ContentPage
{
	// Created by the Shell for the "csv-import" route, through the service
	// container, which supplies the ViewModel.
	public CsvImportPage(CsvImportViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = viewModel;
	}
}
