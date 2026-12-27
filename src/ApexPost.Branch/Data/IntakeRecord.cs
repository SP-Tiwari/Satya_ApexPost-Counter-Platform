using System.Text.Json.Serialization;

namespace ApexPost.Branch.Data;

// The parcel's condition when it is received at the counter (UC2).
public enum ParcelCondition
{
	Good,
	Damaged,
	Wet,
	Opened
}

// One counter intake (UC2): who received which parcel, when, in what
// condition, with an optional photo and location. It stays on the device
// (IntakeStore); the API has no intake or photo endpoint (see the API gaps in
// WEEK9-DESIGN.md). The end-of-day report (UC7) is built from these records.
public sealed record IntakeRecord
{
	public required Guid Id { get; init; }

	public required string TrackingNumber { get; init; }

	public required string StaffId { get; init; }

	public required DateTime ReceivedAt { get; init; }

	public required ParcelCondition Condition { get; init; }

	public string? Notes { get; init; }

	// The photo file under FileSystem.AppDataDirectory, if one was taken.
	public string? PhotoPath { get; init; }

	// The location fix from "Mark received here", if one was taken.
	public double? Latitude { get; init; }

	public double? Longitude { get; init; }

	public double? AccuracyMetres { get; init; }

	public DateTimeOffset? LocationTime { get; init; }

	[JsonIgnore]
	public bool HasPhoto => PhotoPath is not null;

	[JsonIgnore]
	public bool HasLocation => Latitude is not null && Longitude is not null;

	// The fix as a Location, for CoordinatesConverter; null without a fix.
	[JsonIgnore]
	public Location? Coordinates => HasLocation ? new Location(Latitude!.Value, Longitude!.Value) : null;
}
