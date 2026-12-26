using ApexPost.Branch.Data;
using ApexPost.Branch.Resources.Themes;
using ApexPost.Branch.ViewModels;
using ApexPost.Branch.Views;
using ApexPost.Client;

namespace ApexPost.Branch;

public partial class App : Application
{
	// The one data service and the session, both from the service container
	// (registered in MauiProgram).
	private readonly IShipmentDataService dataService;
	private readonly StaffSession session;

	public App(IShipmentDataService dataService, StaffSession session)
	{
		this.dataService = dataService;
		this.session = session;
		InitializeComponent();

		// The theme dictionary always matches RequestedTheme: the chosen
		// theme, or the device's theme in System mode. RequestedThemeChanged
		// is raised when either changes, so in System mode the app follows a
		// device switch to dark or light while it is open.
		RequestedThemeChanged += (_, e) => UseThemeDictionary(e.RequestedTheme);
		SetThemeMode(BranchPreferences.Theme);
	}

	private static App Instance => (App)Current!;

	// The app starts on the sign-in page.
	protected override Window CreateWindow(IActivationState? activationState) =>
		new(new SignInPage(new SignInViewModel(dataService))) { Title = "ApexPost Branch" };

	// After a successful sign-in the window's root page changes to the Shell,
	// so Back cannot return to the sign-in page. The Shell is never wrapped in
	// a NavigationPage.
	public static void StartSession(StaffTokenResponse staff)
	{
		Instance.session.Staff = staff;
		Instance.SetRootPage(new AppShell(staff));
	}

	// Sign out, or a 401 from the API: forget the token and the signed-in
	// member of staff, and change the root back to the sign-in page, with a
	// notice such as "Session expired".
	public static void EndSession(string? notice)
	{
		Instance.dataService.SignOut();
		Instance.session.Staff = null;
		Instance.SetRootPage(new SignInPage(new SignInViewModel(Instance.dataService, notice)));
	}

	private void SetRootPage(Page page)
	{
		if (Windows.Count > 0)
			Windows[0].Page = page;
	}

	// The theme mode chosen in Settings: Light, Dark, or Unspecified for
	// System. UserAppTheme makes MAUI, the native controls (such as the
	// Windows title bar and the Android system bars) and every
	// {AppThemeBinding} use that theme; Unspecified hands the choice back to
	// the device.
	public static void SetThemeMode(AppTheme mode)
	{
		if (Current is not App app)
			return;

		app.UserAppTheme = mode;
		app.UseThemeDictionary(app.RequestedTheme);
	}

	// Swaps the theme dictionary (same keys, other colours). Every
	// {DynamicResource} that uses those keys updates at once.
	private void UseThemeDictionary(AppTheme theme)
	{
		var dark = theme == AppTheme.Dark;
		var dictionaries = Resources.MergedDictionaries;
		var current = dictionaries.FirstOrDefault(dictionary => dictionary is LightTheme or DarkTheme);
		if (current is DarkTheme == dark && current is not null)
			return;

		if (current is not null)
			dictionaries.Remove(current);
		dictionaries.Add(dark ? new DarkTheme() : new LightTheme());
	}
}
