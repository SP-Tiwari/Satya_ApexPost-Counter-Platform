using ApexPost.Branch.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

// One line of the bag summary's count by city.
public sealed record CityCount(string City, int Count);

// The closed bag's summary (UC3), opened by route (bag-summary) with the
// DispatchBag object itself as a navigation parameter (decision D6).
public sealed partial class BagSummaryViewModel : ObservableObject, IQueryAttributable
{
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(CityCounts), nameof(Items), nameof(CountText), nameof(WeightText), nameof(TimeText))]
	public partial DispatchBag? Bag { get; private set; }

	public IReadOnlyList<CityCount> CityCounts =>
		Bag?.Items.GroupBy(item => item.City, StringComparer.OrdinalIgnoreCase)
			.Select(group => new CityCount(group.Key, group.Count()))
			.OrderBy(line => line.City, StringComparer.OrdinalIgnoreCase)
			.ToArray() ?? [];

	public IReadOnlyList<BagItem> Items => Bag?.Items ?? [];

	public string CountText => Bag is null ? string.Empty : $"{Bag.Count} of {Bag.Limit} parcels";

	public string WeightText => Bag is null ? string.Empty : $"{Bag.TotalWeightKg:F2} kg in total";

	public string TimeText => Bag is null ? string.Empty : $"Opened {Bag.OpenedAt:t}, closed {Bag.ClosedAt:t} by {Bag.StaffId}";

	public void ApplyQueryAttributes(IDictionary<string, object> query)
	{
		if (query.TryGetValue(Routes.Bag, out var value) && value is DispatchBag bag)
			Bag = bag;
	}

	// Back to the dispatch bag page, which already holds a new, empty bag.
	[RelayCommand]
	private static Task NewBagAsync() => Shell.Current.GoToAsync("..");

	// Two pages back, past the bag page, to where the bag was started.
	[RelayCommand]
	private static Task DoneAsync() => Shell.Current.GoToAsync("../..");
}
