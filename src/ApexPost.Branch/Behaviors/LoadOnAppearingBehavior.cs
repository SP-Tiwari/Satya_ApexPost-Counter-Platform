using System.Windows.Input;

namespace ApexPost.Branch.Behaviors;

// Runs a command each time its page appears, so a page can say in XAML
// "load my data when I am shown" instead of overriding OnAppearing in
// code-behind. Dashboard, Shipments and Details use it to run their
// ViewModel's LoadCommand: the data is read again after a save, a delete or
// a return through the flyout. MAUI pages have no Appearing command to bind
// to, and this is the one behaviour the app needs, so it is written here
// rather than taken from a behaviours package.
//
// A behaviour does not inherit its page's BindingContext, so it follows the
// page's BindingContext itself; {Binding LoadCommand} then resolves against
// the page's ViewModel.
public sealed class LoadOnAppearingBehavior : Behavior<Page>
{
	public static readonly BindableProperty CommandProperty =
		BindableProperty.Create(nameof(Command), typeof(ICommand), typeof(LoadOnAppearingBehavior));

	public ICommand? Command
	{
		get => (ICommand?)GetValue(CommandProperty);
		set => SetValue(CommandProperty, value);
	}

	protected override void OnAttachedTo(Page page)
	{
		base.OnAttachedTo(page);
		BindingContext = page.BindingContext;
		page.BindingContextChanged += OnPageBindingContextChanged;
		page.Appearing += OnPageAppearing;
	}

	protected override void OnDetachingFrom(Page page)
	{
		page.Appearing -= OnPageAppearing;
		page.BindingContextChanged -= OnPageBindingContextChanged;
		BindingContext = null;
		base.OnDetachingFrom(page);
	}

	private void OnPageBindingContextChanged(object? sender, EventArgs e) =>
		BindingContext = ((Page)sender!).BindingContext;

	// The command decides: an AsyncRelayCommand that is already running
	// answers CanExecute = false, so a load is never started twice at once.
	private void OnPageAppearing(object? sender, EventArgs e)
	{
		if (Command?.CanExecute(null) == true)
			Command.Execute(null);
	}
}
