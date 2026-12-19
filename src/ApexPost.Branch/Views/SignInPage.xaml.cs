using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

public partial class SignInPage : ContentPage
{
	public SignInPage(SignInViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = viewModel;
	}

	// Purely visual: Return on the staff ID moves the cursor to the password.
	private void OnStaffIdCompleted(object? sender, EventArgs e) => PasswordEntry.Focus();
}
