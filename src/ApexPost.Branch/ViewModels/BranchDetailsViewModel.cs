using ApexPost.Branch.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

// A branch's details (UC6), opened by route: branch-details?branchId=BR-PUN-01.
// Only the ID is passed, and the branch is read from the catalog when the
// page appears: the catalog is the source, so the page never shows a stale
// copy (decision D6).
public sealed partial class BranchDetailsViewModel : ObservableObject, IQueryAttributable
{
	private string? branchId;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(CoordinatesText))]
	public partial BranchOffice? Office { get; private set; }

	public string CoordinatesText => Office is null ? string.Empty : $"{Office.Latitude:F4}, {Office.Longitude:F4}";

	public void ApplyQueryAttributes(IDictionary<string, object> query)
	{
		if (query.TryGetValue(Routes.BranchId, out var value) && value is string id)
			branchId = id;
	}

	[RelayCommand]
	private async Task LoadAsync()
	{
		if (branchId is not null)
			Office = await BranchCatalog.FindAsync(branchId);
	}
}
