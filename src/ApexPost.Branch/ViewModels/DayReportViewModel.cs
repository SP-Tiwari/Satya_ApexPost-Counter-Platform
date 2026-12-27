using System.Collections.ObjectModel;
using System.Text;
using ApexPost.Branch.Data;
using CommunityToolkit.Maui.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

// One line of the report's count by condition.
public sealed record ConditionCount(ParcelCondition Condition, int Count);

// The end-of-day report (UC7), opened by route (day-report) from the
// dashboard. It gathers today's counter intakes from the device (UC2), shows
// a summary first (the count by condition, with photo, with location), and
// exports them as a CSV file with the Toolkit's FileSaver, which asks staff
// where to save it (Android: the system file dialog; Windows: Save As).
public sealed partial class DayReportViewModel : ViewModelBase
{
	private readonly IntakeStore store;
	private readonly IFileSaver fileSaver;

	public DayReportViewModel(IntakeStore store, IFileSaver fileSaver)
	{
		this.store = store;
		this.fileSaver = fileSaver;
		Day = DateTime.Today;
		SummaryText = string.Empty;
	}

	public DateTime Day { get; }

	public ObservableCollection<IntakeRecord> Records { get; } = [];

	public ObservableCollection<ConditionCount> ByCondition { get; } = [];

	[ObservableProperty]
	public partial string SummaryText { get; private set; }

	// Where the last export was saved, or why it was not.
	[ObservableProperty]
	public partial string? ExportResult { get; private set; }

	protected override void OnBusyChanged() => ExportCommand.NotifyCanExecuteChanged();

	// Run when the page appears.
	[RelayCommand]
	private Task LoadAsync() => RunAsync(async () =>
	{
		var today = (await store.GetAllAsync())
			.Where(record => record.ReceivedAt.Date == Day)
			.OrderBy(record => record.ReceivedAt)
			.ToArray();

		Records.Clear();
		foreach (var record in today)
			Records.Add(record);

		ByCondition.Clear();
		foreach (var condition in Enum.GetValues<ParcelCondition>())
			ByCondition.Add(new ConditionCount(condition, today.Count(record => record.Condition == condition)));

		SummaryText = $"{today.Length} parcel(s) received · {today.Count(r => r.HasPhoto)} with a photo · {today.Count(r => r.HasLocation)} with a location";
		ExportCommand.NotifyCanExecuteChanged();
	});

	private bool CanExport() => !IsBusy && Records.Count > 0;

	// FileSaver (CommunityToolkit.Maui): staff choose where the file goes.
	[RelayCommand(CanExecute = nameof(CanExport))]
	private async Task ExportAsync(CancellationToken cancellationToken)
	{
		ExportResult = null;
		var csv = new StringBuilder();
		csv.AppendLine(Csv.Line(["Time", "TrackingNumber", "Condition", "Latitude", "Longitude", "AccuracyMetres", "Photo", "StaffId", "Notes"]));
		foreach (var r in Records)
			csv.AppendLine(Csv.Line([
				r.ReceivedAt.ToString("yyyy-MM-dd HH:mm:ss"),
				r.TrackingNumber,
				r.Condition.ToString(),
				r.Latitude?.ToString("F6", System.Globalization.CultureInfo.InvariantCulture),
				r.Longitude?.ToString("F6", System.Globalization.CultureInfo.InvariantCulture),
				r.AccuracyMetres?.ToString("F0", System.Globalization.CultureInfo.InvariantCulture),
				r.HasPhoto ? "Yes" : "No",
				r.StaffId,
				r.Notes]));

		// The UTF-8 marker (BOM) comes first, so that Excel reads the notes as
		// UTF-8; GetBytes does not write it.
		using var stream = new MemoryStream([.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(csv.ToString())]);
		var result = await fileSaver.SaveAsync($"apexpost-intake-{Day:yyyy-MM-dd}.csv", stream, cancellationToken);
		ExportResult = result.IsSuccessful
			? $"Saved {Records.Count} record(s) to {result.FilePath}"
			: $"Not saved: {result.Exception?.Message}";
	}
}
