using ApexPost.Client;

namespace ApexPost.Branch.Data;

// The member of staff signed in for this session (the sign-in result: name,
// staff ID and role). Pages are now created by the Shell through the app's
// service container, so the sign-in result can no longer be handed to a
// ViewModel's constructor by App; it is kept here instead, set by
// App.StartSession and cleared by App.EndSession. The JWT itself stays in
// ApiShipmentDataService, in memory only.
public sealed class StaffSession
{
	public StaffTokenResponse? Staff { get; set; }

	// Only screens after sign-in read this, so a missing sign-in is a bug.
	public StaffTokenResponse Current =>
		Staff ?? throw new InvalidOperationException("No member of staff is signed in.");
}
