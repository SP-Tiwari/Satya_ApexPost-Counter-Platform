using System.ComponentModel.DataAnnotations;
using ApexPost.Application.Validation;

namespace ApexPost.Api.Models.V2;

/// <summary>A member of staff's sign-in.</summary>
public sealed record StaffTokenRequest
{
	/// <summary>The staff ID, such as demo-staff-04. Required.</summary>
	/// <example>demo-staff-04</example>
	[Required, StringLength(InputLimits.StaffId)]
	public string? StaffId { get; init; }

	/// <summary>The staff member's password. Required. It is never stored, logged or returned.</summary>
	[Required, StringLength(256)]
	public string? Password { get; init; }
}

/// <summary>An access token for a member of staff.</summary>
/// <param name="AccessToken">The signed JWT, sent as <c>Authorization: Bearer {accessToken}</c>.</param>
/// <param name="TokenType">Always Bearer.</param>
/// <param name="ExpiresAtUtc">When the token stops being accepted.</param>
/// <param name="StaffId">The signed-in staff member's ID.</param>
/// <param name="Name">The staff member's name.</param>
/// <param name="Role">The API role in the token: Admin for an administrator, otherwise Staff (read-only).</param>
/// <param name="StaffRole">The staff member's role at the counter: CounterClerk, BranchManager, Auditor or Administrator.</param>
public sealed record StaffTokenResponse(
	string AccessToken,
	string TokenType,
	DateTimeOffset ExpiresAtUtc,
	string StaffId,
	string Name,
	string Role,
	string StaffRole);
