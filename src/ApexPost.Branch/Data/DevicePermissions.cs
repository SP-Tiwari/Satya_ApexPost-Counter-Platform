namespace ApexPost.Branch.Data;

// Camera and location permissions, asked for at the moment a feature needs
// them (Permissions.RequestAsync), never at start-up. The outcome tells the
// screen what to show: the feature, a "refused" message with Try again and
// Open settings, or (refused permanently) a message with Open settings only.
public enum PermissionOutcome
{
	Granted,
	Denied,
	DeniedPermanently
}

public static class DevicePermissions
{
	// Android shows its permission dialog only while the user has not refused
	// for good. After a refusal, ShouldShowRationale is true when the app may
	// still ask again, and false when the user refused permanently ("Don't
	// allow" twice, or "Don't ask again"): RequestAsync then returns Denied at
	// once, without a dialog, and only the system settings can change it.
	public static async Task<PermissionOutcome> RequestAsync<TPermission>()
		where TPermission : Permissions.BasePermission, new()
	{
		if (await Permissions.CheckStatusAsync<TPermission>() == PermissionStatus.Granted)
			return PermissionOutcome.Granted;

		if (await Permissions.RequestAsync<TPermission>() == PermissionStatus.Granted)
			return PermissionOutcome.Granted;

		return Permissions.ShouldShowRationale<TPermission>()
			? PermissionOutcome.Denied
			: PermissionOutcome.DeniedPermanently;
	}

	// The app's page in the system settings, where a refused permission can be
	// allowed again.
	public static void OpenSettings() => AppInfo.Current.ShowSettingsUI();
}
