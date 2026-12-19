using ApexPost.Branch.Mvvm;
using ApexPost.Client;

namespace ApexPost.Branch.ViewModels;

// Settings screen: the theme switch, the API address in use, and sign out.
public sealed class SettingsViewModel : ViewModelBase
{
	private bool isDarkTheme;

	public SettingsViewModel(StaffTokenResponse staff)
	{
		StaffText = $"{staff.Name} ({staff.StaffId})";
		RoleText = staff.Role == "Admin" ? "Administrator" : "Read-only staff";
		isDarkTheme = Application.Current?.UserAppTheme == AppTheme.Dark;
		SignOutCommand = new RelayCommand(() => App.EndSession("You have signed out."));
	}

	public string StaffText { get; }

	public string RoleText { get; }

	public string ApiAddress => ApiEndpoints.BaseAddress;

	// Two-way bound to the Switch: turning it on or off switches the theme
	// at runtime.
	public bool IsDarkTheme
	{
		get => isDarkTheme;
		set
		{
			if (SetProperty(ref isDarkTheme, value))
				App.ApplyTheme(value ? AppTheme.Dark : AppTheme.Light);
		}
	}

	// Sign out makes no API call: it forgets the in-memory token and returns
	// to the sign-in page.
	public RelayCommand SignOutCommand { get; }
}
