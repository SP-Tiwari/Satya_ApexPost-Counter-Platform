using ApexPost.Branch.Data;

namespace ApexPost.Branch;

// Milestone 1 foundation check (code-behind is allowed in Week 7). Replaced by
// the real screens in Milestone 2.
public partial class MainPage : ContentPage
{
	private readonly IShipmentDataService dataService;
	private bool loaded;

	public MainPage(IShipmentDataService dataService)
	{
		InitializeComponent();
		this.dataService = dataService;
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		if (loaded)
			return;
		loaded = true;

		// The in-memory stand-in accepts any password for the demo IDs.
		await dataService.SignInAsync("demo-staff-04", "in-memory");
		var page = await dataService.ListShipmentsAsync(1, 10, status: null, city: null);
		ShipmentsView.ItemsSource = page.Items;
		SummaryLabel.Text = $"Page {page.Page}: {page.Items.Count} of {page.TotalCount} shipments";
	}

	private void OnThemeClicked(object? sender, EventArgs e) =>
		App.ApplyTheme(Application.Current?.UserAppTheme == AppTheme.Dark ? AppTheme.Light : AppTheme.Dark);
}
