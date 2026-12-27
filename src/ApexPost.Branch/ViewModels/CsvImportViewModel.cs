using System.Collections.ObjectModel;
using System.Globalization;
using ApexPost.Branch.Data;
using ApexPost.Client;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

// CSV bulk import (UC5), opened by route (csv-import) from the dashboard.
// Staff pick a .csv file (FilePicker, with a file-type filter per platform);
// the app parses it and previews the rows in two groups, valid and invalid,
// each invalid row with its reason; then it creates the valid rows through
// the API one by one, with progress and Cancel, and shows each answer (201,
// 400, 409) against its row.
//
// The rules below are placeholders until the owner's decision D5 (see
// WEEK9-DESIGN.md): invalid rows are listed and not sent; the import carries
// on past a refused row; a tracking number repeated in the file is invalid
// from its second line; at most MaximumRows data rows per file.
public sealed partial class CsvImportViewModel : ViewModelBase
{
	public const int MaximumRows = 500;

	// The expected header, in this order.
	private static readonly string[] Columns = ["TrackingNumber", "RecipientName", "RecipientPhone", "RecipientAddress", "RecipientCity", "WeightKg"];

	private readonly IShipmentDataService dataService;

	public CsvImportViewModel(IShipmentDataService dataService)
	{
		this.dataService = dataService;
		FileName = StatusText = string.Empty;
	}

	public ObservableCollection<ImportGroup> Groups { get; } = [];

	[ObservableProperty]
	public partial string FileName { get; private set; }

	[ObservableProperty]
	public partial string StatusText { get; private set; }

	// 0 to 1 while the import runs.
	[ObservableProperty]
	public partial double Progress { get; private set; }

	// The progress counts, shown with StringFormat as "7 of 12 processed".
	[ObservableProperty]
	public partial int ProcessedCount { get; private set; }

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(HasImportStarted))]
	public partial int ImportTotal { get; private set; }

	public bool HasImportStarted => ImportTotal > 0;

	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(PickFileCommand), nameof(ImportCommand))]
	public partial bool IsImporting { get; private set; }

	private IEnumerable<ImportRow> ReadyRows =>
		Groups.SelectMany(group => group).Where(row => row.State == ImportRowState.Ready);

	private bool CanPick() => !IsImporting;

	// FilePicker with a filter per platform: the CSV MIME types on Android,
	// the .csv extension on Windows.
	[RelayCommand(CanExecute = nameof(CanPick))]
	private async Task PickFileAsync()
	{
		var csvTypes = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
		{
			[DevicePlatform.Android] = new[] { "text/csv", "text/comma-separated-values", "application/csv" },
			[DevicePlatform.WinUI] = new[] { ".csv" }
		});
		FileResult? file = null;
		if (!await RunAsync(async () => file = await FilePicker.Default.PickAsync(new PickOptions { PickerTitle = "Choose a shipments CSV file", FileTypes = csvTypes }))
			|| file is null)
			return;

		string text;
		await using (var stream = await file.OpenReadAsync())
		using (var reader = new StreamReader(stream))
			text = await reader.ReadToEndAsync();

		FileName = file.FileName;
		Preview(text);
	}

	private void Preview(string text)
	{
		Groups.Clear();
		Progress = 0;
		ProcessedCount = ImportTotal = 0;
		var records = Csv.Parse(text).Where(r => r.Count > 1 || r[0].Length > 0).ToList();
		if (records.Count == 0 || !records[0].Select(f => f.Trim()).SequenceEqual(Columns, StringComparer.OrdinalIgnoreCase))
		{
			StatusText = $"The file must start with the header: {string.Join(",", Columns)}";
			ImportCommand.NotifyCanExecuteChanged();
			return;
		}
		if (records.Count - 1 > MaximumRows)
		{
			StatusText = $"The file has {records.Count - 1} rows; at most {MaximumRows} can be imported at once.";
			ImportCommand.NotifyCanExecuteChanged();
			return;
		}

		var rows = new List<ImportRow>();
		var firstLine = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
		for (var i = 1; i < records.Count; i++)
			rows.Add(Check(i + 1, records[i], firstLine));

		var valid = rows.Where(r => r.State == ImportRowState.Ready).ToArray();
		var invalid = rows.Where(r => r.State == ImportRowState.Invalid).ToArray();
		Groups.Add(new ImportGroup($"Ready to import ({valid.Length})", valid));
		Groups.Add(new ImportGroup($"Invalid, not imported ({invalid.Length})", invalid));
		StatusText = $"{rows.Count} row(s): {valid.Length} ready, {invalid.Length} invalid.";
		ImportCommand.NotifyCanExecuteChanged();
	}

	// The device's checks. The API judges the rest (phone format, weight
	// range, an existing tracking number), and its answer appears on the row.
	private static ImportRow Check(int lineNumber, List<string> fields, Dictionary<string, int> firstLine)
	{
		string Field(int index) => index < fields.Count ? fields[index].Trim() : string.Empty;
		var trackingNumber = TrackingNumbers.Normalize(Field(0));
		var name = Field(1);

		string? reason = null;
		if (fields.Count != Columns.Length)
			reason = $"Expected {Columns.Length} fields, found {fields.Count}.";
		else if (!TrackingNumbers.IsValid(trackingNumber))
			reason = $"Tracking number \"{Field(0)}\" is not APX- and eight digits.";
		else if (firstLine.TryGetValue(trackingNumber, out var earlier))
			reason = $"Duplicate of line {earlier} in this file.";
		else if (new[] { name, Field(2), Field(3), Field(4) }.Any(string.IsNullOrEmpty))
			reason = "A recipient field is empty (name, phone, address and city are required).";
		else if (!decimal.TryParse(Field(5), NumberStyles.Number, CultureInfo.InvariantCulture, out _))
			reason = $"Weight \"{Field(5)}\" is not a number.";

		if (reason is not null)
			return new ImportRow(lineNumber, trackingNumber, name) { State = ImportRowState.Invalid, Reason = reason };

		firstLine[trackingNumber] = lineNumber;
		return new ImportRow(lineNumber, trackingNumber, name)
		{
			State = ImportRowState.Ready,
			Reason = "Ready",
			Request = new CreateShipmentRequest
			{
				TrackingNumber = trackingNumber,
				RecipientName = name,
				RecipientPhone = Field(2),
				RecipientAddress = Field(3),
				RecipientCity = Field(4),
				WeightKg = decimal.Parse(Field(5), NumberStyles.Number, CultureInfo.InvariantCulture)
			}
		};
	}

	private bool CanImport() => !IsImporting && ReadyRows.Any();

	// POST /api/v2/shipments for each valid row, in file order. Cancel
	// (ImportCancelCommand, generated by IncludeCancelCommand) stops before
	// the next row; rows not yet sent are marked "Not sent".
	[RelayCommand(CanExecute = nameof(CanImport), IncludeCancelCommand = true)]
	private async Task ImportAsync(CancellationToken cancellationToken)
	{
		var rows = ReadyRows.ToArray();
		IsImporting = true;
		Progress = 0;
		ProcessedCount = 0;
		ImportTotal = rows.Length;
		try
		{
			for (var i = 0; i < rows.Length; i++)
			{
				var row = rows[i];
				if (cancellationToken.IsCancellationRequested)
				{
					foreach (var rest in rows.Skip(i))
					{
						rest.State = ImportRowState.NotSent;
						rest.Reason = "Not sent: the import was cancelled.";
					}
					break;
				}

				StatusText = $"Importing {row.TrackingNumber}…";
				row.State = ImportRowState.Sending;
				row.Reason = "Sending…";
				try
				{
					await dataService.CreateShipmentAsync(row.Request!);
					row.State = ImportRowState.Created;
					row.Reason = "Created (201)";
				}
				catch (Exception exception)
				{
					var error = ApiError.From(exception);
					if (error.IsSessionExpired)
					{
						App.EndSession(ApiError.SessionExpiredMessage);
						return;
					}
					row.State = ImportRowState.Refused;
					row.Reason = error.FieldErrors.Count > 0
						? $"Refused ({error.Status}): {string.Join(" ", error.FieldErrors.Values)}"
						: $"Refused ({error.Status?.ToString(CultureInfo.InvariantCulture) ?? "no answer"}): {error.Message}";
				}
				ProcessedCount = i + 1;
				Progress = (double)ProcessedCount / rows.Length;
			}

			var all = rows.Length;
			StatusText = $"Done: {rows.Count(r => r.State == ImportRowState.Created)} created, "
				+ $"{rows.Count(r => r.State == ImportRowState.Refused)} refused by the API, "
				+ $"{rows.Count(r => r.State == ImportRowState.NotSent)} not sent, of {all}.";
		}
		finally
		{
			IsImporting = false;
		}
	}
}
