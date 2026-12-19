using ApexPost.Branch.Mvvm;

namespace ApexPost.Branch.Controls;

public partial class BottomBar : ContentView
{
	// The route of the page the bar is on: "dashboard", "shipments" or
	// "settings", the same strings as the FlyoutItem routes.
	public static readonly BindableProperty ActiveRouteProperty = BindableProperty.Create(
		nameof(ActiveRoute),
		typeof(string),
		typeof(BottomBar),
		string.Empty,
		propertyChanged: (bindable, _, _) => ((BottomBar)bindable).Highlight());

	public BottomBar()
	{
		NavigateCommand = new AsyncRelayCommand(NavigateAsync);
		InitializeComponent();
		Highlight();
	}

	public string ActiveRoute
	{
		get => (string)GetValue(ActiveRouteProperty);
		set => SetValue(ActiveRouteProperty, value);
	}

	public AsyncRelayCommand NavigateCommand { get; }

	// Absolute Shell navigation to another flyout route. The active route is
	// not navigated to again.
	private Task NavigateAsync(object? parameter) =>
		parameter is string route && route != ActiveRoute
			? Shell.Current.GoToAsync($"//{route}")
			: Task.CompletedTask;

	// Purely visual: the active item is filled, the others are plain text.
	private void Highlight()
	{
		if (DashboardButton is null)
			return;

		foreach (var (button, route) in new[] { (DashboardButton, "dashboard"), (ShipmentsButton, "shipments"), (SettingsButton, "settings") })
			button.Style = (Style)Application.Current!.Resources[route == ActiveRoute ? "BottomBarActiveItemStyle" : "BottomBarItemStyle"];
	}
}
