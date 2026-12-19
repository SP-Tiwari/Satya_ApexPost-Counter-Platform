using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ApexPost.Branch.Mvvm;

// The app's own INotifyPropertyChanged base class. A ViewModel property calls
// SetProperty in its setter; when the value really changes, PropertyChanged
// tells every binding to read the property again. [CallerMemberName] fills in
// the property's name, so it is never typed as a string.
public abstract class ObservableObject : INotifyPropertyChanged
{
	public event PropertyChangedEventHandler? PropertyChanged;

	protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
	{
		if (EqualityComparer<T>.Default.Equals(field, value))
			return false;

		field = value;
		OnPropertyChanged(propertyName);
		return true;
	}

	protected void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
