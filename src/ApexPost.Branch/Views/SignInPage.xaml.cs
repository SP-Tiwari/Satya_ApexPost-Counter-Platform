using ApexPost.Branch.Data;

namespace ApexPost.Branch.Views;

// Week 7: the page's behaviour is in code-behind for now; Milestone 3 moves it
// into SignInViewModel.
public partial class SignInPage : ContentPage
{
	private readonly IShipmentDataService dataService;

	public SignInPage(IShipmentDataService dataService, string? notice = null)
	{
		InitializeComponent();
		this.dataService = dataService;
		NoticeLabel.Text = notice;
		NoticeLabel.IsVisible = !string.IsNullOrEmpty(notice);
	}

	// The button is enabled only when both fields are filled.
	private void OnFieldChanged(object? sender, TextChangedEventArgs e) =>
		SignInButton.IsEnabled = CanSignIn();

	private void OnStaffIdCompleted(object? sender, EventArgs e) => PasswordEntry.Focus();

	private async void OnSignInClicked(object? sender, EventArgs e)
	{
		if (!CanSignIn() || BusyIndicator.IsRunning)
			return;

		SetBusy(true);
		ErrorLabel.IsVisible = false;
		try
		{
			var staff = await dataService.SignInAsync(StaffIdEntry.Text.Trim(), PasswordEntry.Text);
			((App)Application.Current!).ShowMain(staff);
		}
		catch (Exception exception)
		{
			var error = ApiError.From(exception);
			// On the sign-in page a 401 means wrong credentials, not an ended session.
			ErrorLabel.Text = error.Status == 401 ? "The staff ID or password is incorrect." : error.Message;
			ErrorLabel.IsVisible = true;
			PasswordEntry.Text = string.Empty;
		}
		finally
		{
			SetBusy(false);
		}
	}

	private bool CanSignIn() =>
		!string.IsNullOrWhiteSpace(StaffIdEntry.Text) && !string.IsNullOrEmpty(PasswordEntry.Text);

	private void SetBusy(bool busy)
	{
		BusyIndicator.IsRunning = busy;
		BusyIndicator.IsVisible = busy;
		SignInButton.IsEnabled = !busy && CanSignIn();
	}
}
