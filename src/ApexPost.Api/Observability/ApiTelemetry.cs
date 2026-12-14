using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace ApexPost.Api.Observability;

/// <summary>
/// The API's own telemetry (Week 6 A5): the <c>ApexPost.Api</c> ActivitySource
/// for custom spans and the <c>ApexPost.Api</c> Meter for custom metrics. Both
/// are registered with OpenTelemetry in Program.cs. See OBSERVABILITY.md.
/// </summary>
public static class ApiTelemetry
{
	/// <summary>The name of the ActivitySource and the Meter.</summary>
	public const string Name = "ApexPost.Api";

	/// <summary>The custom span around a scan batch upload.</summary>
	public const string ScanUploadActivity = "ApexPost.ScanUpload";

	/// <summary>The custom counter of uploaded scans.</summary>
	public const string ScansUploadedMetric = "apexpost.scans.uploaded";

	/// <summary>Starts custom spans.</summary>
	public static readonly ActivitySource Source = new(Name);

	private static readonly Meter Meter = new(Name);

	/// <summary>
	/// Scans received in upload batches, tagged with <c>outcome</c>: accepted,
	/// duplicate or rejected. The courier ID is not a tag, so the metric holds
	/// no personal data and its cardinality stays low.
	/// </summary>
	public static readonly Counter<long> ScansUploaded = Meter.CreateCounter<long>(
		ScansUploadedMetric, unit: "{scan}", description: "Scans received in courier upload batches, by outcome.");

	/// <summary>Records one batch's outcome on the counter.</summary>
	/// <param name="accepted">Scans stored.</param>
	/// <param name="duplicates">Scans already recorded.</param>
	/// <param name="rejected">Scans refused.</param>
	public static void RecordScanBatch(int accepted, int duplicates, int rejected)
	{
		ScansUploaded.Add(accepted, new KeyValuePair<string, object?>("outcome", "accepted"));
		ScansUploaded.Add(duplicates, new KeyValuePair<string, object?>("outcome", "duplicate"));
		ScansUploaded.Add(rejected, new KeyValuePair<string, object?>("outcome", "rejected"));
	}
}
