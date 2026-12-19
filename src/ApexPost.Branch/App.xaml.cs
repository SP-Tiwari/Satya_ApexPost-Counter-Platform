using ApexPost.Branch.Data;
using ApexPost.Branch.Resources.Themes;

namespace ApexPost.Branch;

public partial class App : Application
{
	// The data service is created once, here, and handed to each page through
	// its constructor. Week 8 replaces InMemoryShipmentDataService with
	// ApiShipmentDataService on this one line; nothing else changes.
	private readonly IShipmentDataService dataService = new InMemoryShipmentDataService();

	public App()
	{
		InitializeComponent();
		ApplyTheme(RequestedTheme == AppTheme.Dark ? AppTheme.Dark : AppTheme.Light);
	}

	protected override Window CreateWindow(IActivationState? activationState) =>
		new(new NavigationPage(new MainPage(dataService))) { Title = "ApexPost Branch" };

	// Runtime theme switch: swaps the theme dictionary (same keys, other
	// colours). Every {DynamicResource} that uses those keys updates at once.
	// UserAppTheme also tells the native controls (such as the Windows title
	// bar and the Android system bars) which theme is in use.
	public static void ApplyTheme(AppTheme theme)
	{
		if (Current is not { } app)
			return;

		var dictionaries = app.Resources.MergedDictionaries;
		var current = dictionaries.FirstOrDefault(dictionary => dictionary is LightTheme or DarkTheme);
		if (current is not null)
			dictionaries.Remove(current);
		dictionaries.Add(theme == AppTheme.Dark ? new DarkTheme() : new LightTheme());
		app.UserAppTheme = theme;
	}
}
