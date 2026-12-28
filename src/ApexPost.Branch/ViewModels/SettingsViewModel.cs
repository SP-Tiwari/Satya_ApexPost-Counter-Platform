using ApexPost.Branch.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

// One choice in the theme Picker. Unspecified means "System": follow the
// device's theme.
public sealed record ThemeOption(AppTheme Mode, string Text);

// Settings screen: the theme mode, the dispatch bag limit, the API address in
// use, and sign out. The theme and the bag limit are saved with Preferences
// as soon as they change, so they survive a restart.
public sealed partial class SettingsViewModel : ViewModelBase
{
	public SettingsViewModel(StaffSession session)
	{
		var staff = session.Current;
		StaffText = $"{staff.Name} ({staff.StaffId})";
		RoleText = staff.Role == "Admin" ? "Administrator" : "Read-only staff";

		var savedTheme = BranchPreferences.Theme;
		SelectedTheme = ThemeOptions.FirstOrDefault(option => option.Mode == savedTheme) ?? ThemeOptions[0];
		BagLimit = BranchPreferences.BagLimit;
	}

	public string StaffText { get; }

	public string RoleText { get; }

	public string ApiAddress => ApiEndpoints.BaseAddress;

	public IReadOnlyList<ThemeOption> ThemeOptions { get; } = new ThemeOption[]
	{
		new(AppTheme.Unspecified, "System (follow the device)"),
		new(AppTheme.Light, "Light"),
		new(AppTheme.Dark, "Dark")
	};

	// Two-way bound to the theme Picker.
	[ObservableProperty]
	public partial ThemeOption SelectedTheme { get; set; }

	public int MinimumBagLimit => BranchPreferences.MinimumBagLimit;

	public int MaximumBagLimit => BranchPreferences.MaximumBagLimit;

	// Two-way bound to the bag limit Stepper.
	[ObservableProperty]
	public partial int BagLimit { get; set; }

	partial void OnSelectedThemeChanged(ThemeOption value)
	{
		BranchPreferences.Theme = value.Mode;
		App.SetThemeMode(value.Mode);
	}

	partial void OnBagLimitChanged(int value) => BranchPreferences.BagLimit = value;

	// Sign out makes no API call: it forgets the in-memory token and returns
	// to the sign-in page.
	[RelayCommand]
	private static void SignOut() => App.EndSession("You have signed out.");
}
