using System.Windows.Input;

namespace ApexPost.Branch.Mvvm;

// The app's own ICommand for asynchronous actions: sign-in, load, refresh,
// save, delete and navigation. While the action runs, CanExecute returns
// false, so a bound button is disabled and a second tap (or a second Execute
// call) does nothing: a double tap cannot create two shipments.
public sealed class AsyncRelayCommand : ICommand
{
	private readonly Func<object?, Task> execute;
	private readonly Func<object?, bool>? canExecute;
	private bool isExecuting;

	public AsyncRelayCommand(Func<Task> execute, Func<bool>? canExecute = null)
		: this(_ => execute(), canExecute is null ? null : _ => canExecute())
	{
	}

	public AsyncRelayCommand(Func<object?, Task> execute, Func<object?, bool>? canExecute = null)
	{
		this.execute = execute;
		this.canExecute = canExecute;
	}

	public event EventHandler? CanExecuteChanged;

	public bool IsExecuting => isExecuting;

	public bool CanExecute(object? parameter) => !isExecuting && (canExecute?.Invoke(parameter) ?? true);

	// ICommand.Execute returns void, so it starts the task; the ViewModels'
	// actions catch their own errors, so nothing escapes from here.
	public async void Execute(object? parameter) => await ExecuteAsync(parameter);

	public async Task ExecuteAsync(object? parameter = null)
	{
		if (!CanExecute(parameter))
			return;

		isExecuting = true;
		RaiseCanExecuteChanged();
		try
		{
			await execute(parameter);
		}
		finally
		{
			isExecuting = false;
			RaiseCanExecuteChanged();
		}
	}

	public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
