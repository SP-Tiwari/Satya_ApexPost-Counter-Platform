using ApexPost.Branch.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

// Sign-in screen. The command is enabled only when both fields are filled
// (simple form validation); the API is the judge of the credentials.
public sealed partial class SignInViewModel : ViewModelBase
{
	private readonly IShipmentDataService dataService;

	public SignInViewModel(IShipmentDataService dataService, string? notice = null)
	{
		this.dataService = dataService;
		Notice = notice;
		StaffId = string.Empty;
		Password = string.Empty;
	}

	// "Session expired" or "You have signed out", shown above the form.
	public string? Notice { get; }

	// Each change re-checks SignInCommand.CanExecute, so the button is enabled
	// as soon as both fields are filled.
	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(SignInCommand))]
	public partial string StaffId { get; set; }

	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(SignInCommand))]
	public partial string Password { get; set; }

	// On this screen a 401 means wrong credentials, not an ended session.
	protected override bool EndsSessionOnUnauthorized => false;

	protected override void OnBusyChanged() => SignInCommand.NotifyCanExecuteChanged();

	private bool CanSignIn() =>
		!IsBusy && !string.IsNullOrWhiteSpace(StaffId) && !string.IsNullOrEmpty(Password);

	// Generates SignInCommand (an IAsyncRelayCommand). Concurrent executions
	// are refused, so a double tap cannot start two sign-ins.
	[RelayCommand(CanExecute = nameof(CanSignIn), AllowConcurrentExecutions = false)]
	private async Task SignInAsync()
	{
		var signedIn = await RunAsync(
			async () => App.StartSession(await dataService.SignInAsync(StaffId.Trim(), Password)),
			error =>
			{
				if (error.Status == 401)
					ErrorMessage = "The staff ID or password is incorrect.";
			});
		if (!signedIn)
			Password = string.Empty;
	}
}
