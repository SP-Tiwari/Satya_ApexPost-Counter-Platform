using ApexPost.Client;

namespace ApexPost.Branch.Views;

// Week 7: the page's behaviour is in code-behind for now; Milestone 3 moves it
// into SettingsViewModel.
public partial class SettingsPage : ContentPage
{
	public SettingsPage(StaffTokenResponse staff)
	{
		InitializeComponent();
		StaffLabel.Text = $"{staff.Name} ({staff.StaffId})";
		RoleLabel.Text = staff.Role == "Admin" ? "Administrator" : "Read-only staff";
		DarkThemeSwitch.IsToggled = Application.Current?.UserAppTheme == AppTheme.Dark;
	}

	private void OnDarkThemeToggled(object? sender, ToggledEventArgs e) =>
		App.ApplyTheme(e.Value ? AppTheme.Dark : AppTheme.Light);

	// Sign out makes no API call: it forgets the in-memory token and returns
	// to the sign-in page.
	private void OnSignOutClicked(object? sender, EventArgs e) =>
		((App)Application.Current!).ShowSignIn("You have signed out.");
}
