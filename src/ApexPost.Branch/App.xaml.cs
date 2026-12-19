using ApexPost.Branch.Data;
using ApexPost.Branch.Resources.Themes;
using ApexPost.Branch.ViewModels;
using ApexPost.Branch.Views;
using ApexPost.Client;

namespace ApexPost.Branch;

public partial class App : Application
{
	// The data service is created once, here, and handed to each ViewModel
	// through its constructor. Week 8 replaces InMemoryShipmentDataService
	// with ApiShipmentDataService on this one line; nothing else changes.
	private readonly IShipmentDataService dataService = new InMemoryShipmentDataService();

	public App()
	{
		InitializeComponent();
		ApplyTheme(RequestedTheme == AppTheme.Dark ? AppTheme.Dark : AppTheme.Light);
	}

	private static App Instance => (App)Current!;

	// The app starts on the sign-in page.
	protected override Window CreateWindow(IActivationState? activationState) =>
		new(new SignInPage(new SignInViewModel(dataService))) { Title = "ApexPost Branch" };

	// After a successful sign-in the window's root page changes to the Shell,
	// so Back cannot return to the sign-in page. The Shell is never wrapped in
	// a NavigationPage.
	public static void StartSession(StaffTokenResponse staff) =>
		Instance.SetRootPage(new AppShell(Instance.dataService, staff));

	// Sign out, or a 401 from the API: forget the token and change the root
	// back to the sign-in page, with a notice such as "Session expired".
	public static void EndSession(string? notice)
	{
		Instance.dataService.SignOut();
		Instance.SetRootPage(new SignInPage(new SignInViewModel(Instance.dataService, notice)));
	}

	private void SetRootPage(Page page)
	{
		if (Windows.Count > 0)
			Windows[0].Page = page;
	}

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
