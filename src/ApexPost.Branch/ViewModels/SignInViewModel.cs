using ApexPost.Branch.Data;
using ApexPost.Branch.Mvvm;

namespace ApexPost.Branch.ViewModels;

// Sign-in screen. The command is enabled only when both fields are filled
// (simple form validation); the API is the judge of the credentials.
public sealed class SignInViewModel : ViewModelBase
{
	private readonly IShipmentDataService dataService;
	private string staffId = string.Empty;
	private string password = string.Empty;

	public SignInViewModel(IShipmentDataService dataService, string? notice = null)
	{
		this.dataService = dataService;
		Notice = notice;
		SignInCommand = new AsyncRelayCommand(SignInAsync, CanSignIn);
	}

	// "Session expired" or "You have signed out", shown above the form.
	public string? Notice { get; }

	public AsyncRelayCommand SignInCommand { get; }

	public string StaffId
	{
		get => staffId;
		set
		{
			if (SetProperty(ref staffId, value))
				SignInCommand.RaiseCanExecuteChanged();
		}
	}

	public string Password
	{
		get => password;
		set
		{
			if (SetProperty(ref password, value))
				SignInCommand.RaiseCanExecuteChanged();
		}
	}

	// On this screen a 401 means wrong credentials, not an ended session.
	protected override bool EndsSessionOnUnauthorized => false;

	protected override void OnBusyChanged() => SignInCommand.RaiseCanExecuteChanged();

	private bool CanSignIn() =>
		!IsBusy && !string.IsNullOrWhiteSpace(StaffId) && !string.IsNullOrEmpty(Password);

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
