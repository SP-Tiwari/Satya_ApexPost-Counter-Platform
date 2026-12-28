using ApexPost.Branch.Data;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ApexPost.Branch.ViewModels;

// What every screen's ViewModel shares: IsBusy while a data-service call runs,
// the message for the last refusal, and whether that refusal was a network
// failure (the screen then offers Retry). RunAsync wraps each call: it sets
// IsBusy, turns an exception into a message staff understand (ApiError), and
// ends the session on a 401, so no API error can crash the app.
//
// Built on CommunityToolkit.Mvvm: ObservableObject implements
// INotifyPropertyChanged, and each [ObservableProperty] partial property gets
// a generated body that raises PropertyChanged when the value changes.
public abstract partial class ViewModelBase : ObservableObject
{
	[ObservableProperty]
	public partial bool IsBusy { get; private set; }

	[ObservableProperty]
	public partial string? ErrorMessage { get; protected set; }

	[ObservableProperty]
	public partial bool IsNetworkError { get; private set; }

	// A 401 means the session has ended, except on the sign-in screen, where it
	// means wrong credentials.
	protected virtual bool EndsSessionOnUnauthorized => true;

	// Runs one data-service call. Returns true when it succeeded; on a refusal
	// it shows the message (and hands the ApiError to onError, for field
	// messages) and returns false.
	protected async Task<bool> RunAsync(Func<Task> action, Action<ApiError>? onError = null)
	{
		IsBusy = true;
		ErrorMessage = null;
		IsNetworkError = false;
		try
		{
			await action();
			return true;
		}
		catch (Exception exception)
		{
			var error = ApiError.From(exception);
			if (error.IsSessionExpired && EndsSessionOnUnauthorized)
			{
				App.EndSession(ApiError.SessionExpiredMessage);
				return false;
			}
			ErrorMessage = error.Message;
			IsNetworkError = error.IsNetworkFailure;
			onError?.Invoke(error);
			return false;
		}
		finally
		{
			IsBusy = false;
		}
	}

	// Generated hook: runs after IsBusy changes.
	partial void OnIsBusyChanged(bool value) => OnBusyChanged();

	// IsBusy belongs to this base class, so a derived ViewModel cannot put
	// [NotifyCanExecuteChangedFor] on it; a ViewModel whose commands depend on
	// IsBusy re-checks them here instead.
	protected virtual void OnBusyChanged()
	{
	}
}
