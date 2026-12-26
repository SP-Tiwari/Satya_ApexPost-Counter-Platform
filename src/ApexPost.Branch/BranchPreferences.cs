namespace ApexPost.Branch;

// The settings that survive an app restart, kept on the device with MAUI
// Preferences (Android SharedPreferences; on unpackaged Windows a settings
// file in the user's local app data). Only the Settings screen writes them.
public static class BranchPreferences
{
	private const string ThemeKey = "theme";
	private const string BagLimitKey = "bagLimit";

	// The dispatch bag limit (UC3): the most parcels one bag may hold.
	public const int MinimumBagLimit = 1;
	public const int MaximumBagLimit = 100;
	public const int DefaultBagLimit = 20;

	// Light, Dark, or Unspecified for "System" (follow the device's theme).
	public static AppTheme Theme
	{
		get => Enum.TryParse<AppTheme>(Preferences.Default.Get(ThemeKey, nameof(AppTheme.Unspecified)), out var theme)
			? theme
			: AppTheme.Unspecified;
		set => Preferences.Default.Set(ThemeKey, value.ToString());
	}

	public static int BagLimit
	{
		get => Math.Clamp(Preferences.Default.Get(BagLimitKey, DefaultBagLimit), MinimumBagLimit, MaximumBagLimit);
		set => Preferences.Default.Set(BagLimitKey, Math.Clamp(value, MinimumBagLimit, MaximumBagLimit));
	}
}
