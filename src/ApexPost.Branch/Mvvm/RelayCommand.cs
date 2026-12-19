using System.Windows.Input;

namespace ApexPost.Branch.Mvvm;

// The app's own ICommand for synchronous actions, such as switching the
// details page between Overview and Scan history. A button bound to it is
// enabled while CanExecute returns true; RaiseCanExecuteChanged tells the
// button to ask again.
public sealed class RelayCommand : ICommand
{
	private readonly Action<object?> execute;
	private readonly Func<object?, bool>? canExecute;

	public RelayCommand(Action execute, Func<bool>? canExecute = null)
		: this(_ => execute(), canExecute is null ? null : _ => canExecute())
	{
	}

	public RelayCommand(Action<object?> execute, Func<object?, bool>? canExecute = null)
	{
		this.execute = execute;
		this.canExecute = canExecute;
	}

	public event EventHandler? CanExecuteChanged;

	public bool CanExecute(object? parameter) => canExecute?.Invoke(parameter) ?? true;

	public void Execute(object? parameter)
	{
		if (CanExecute(parameter))
			execute(parameter);
	}

	public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
