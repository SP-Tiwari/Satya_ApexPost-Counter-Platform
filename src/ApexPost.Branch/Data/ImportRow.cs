using System.Collections.ObjectModel;
using ApexPost.Client;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ApexPost.Branch.Data;

// Where one CSV row stands in the import (UC5); RowStateToColorConverter
// colours it.
public enum ImportRowState
{
	Ready,
	Invalid,
	Sending,
	Created,
	Refused,
	NotSent
}

// One data row of an imported CSV file: its fields, whether it passed the
// device's checks, and (after the import) what the API answered.
public sealed partial class ImportRow : ObservableObject
{
	public ImportRow(int lineNumber, string trackingNumber, string recipientName)
	{
		LineNumber = lineNumber;
		TrackingNumber = trackingNumber;
		RecipientName = recipientName;
		Reason = string.Empty;
	}

	public int LineNumber { get; }

	public string TrackingNumber { get; }

	public string RecipientName { get; }

	// What is sent for a valid row; null for an invalid one.
	public CreateShipmentRequest? Request { get; init; }

	[ObservableProperty]
	public partial ImportRowState State { get; set; }

	// Why the row is invalid, or the API's answer.
	[ObservableProperty]
	public partial string Reason { get; set; }
}

// A group of the import preview's grouped CollectionView: the rows to send,
// or the rows the device refused.
public sealed class ImportGroup(string title, IEnumerable<ImportRow> rows) : ObservableCollection<ImportRow>(rows)
{
	public string Title { get; } = title;
}
