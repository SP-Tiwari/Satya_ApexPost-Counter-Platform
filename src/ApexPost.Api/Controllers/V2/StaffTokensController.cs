using System.Net.Mime;
using System.Security.Claims;
using ApexPost.Api.Models.V2;
using ApexPost.Api.Security;
using ApexPost.Application.Services;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using DomainStaffRole = ApexPost.Domain.Enums.StaffRole;

namespace ApexPost.Api.Controllers.V2;

// Week 6 Part B: the admin panel's sign-in. A member of staff signs in with
// the staff ID and password of the counter application; the check is the
// Week 2 StaffAuthenticationService (PBKDF2 hashes, a dummy check for unknown
// IDs, inactive staff refused), on the same credential store. An administrator
// gets the Admin role, which the shipment writes require; anyone else gets the
// Staff role, which only the reads accept, so non-admin staff are read-only by
// the API's own rules. The endpoint is anonymous by necessity and rate limited
// per client address against password guessing.

/// <summary>
/// Staff sign-in: exchanges a staff ID and password for an access token.
/// </summary>
/// <param name="staffAuthentication">Checks the staff ID and password.</param>
/// <param name="tokens">Signs the access token.</param>
/// <param name="options">The token lifetime.</param>
/// <param name="logger">Records refused sign-ins.</param>
[ApiController]
[Route("api/v{version:apiVersion}/auth/token")]
[Tags("Authentication")]
[ApiVersion("2.0")]
[AllowAnonymous]
public sealed class StaffTokensController(
	StaffAuthenticationService staffAuthentication,
	AccessTokenIssuer tokens,
	IOptions<StaffTokenOptions> options,
	ILogger<StaffTokensController> logger) : ControllerBase
{
	/// <summary>Sign in as a member of staff</summary>
	/// <remarks>
	/// Returns an access token for an active member of staff. An administrator's
	/// token has the Admin role and may create, replace and delete shipments;
	/// any other staff member's token has the Staff role and may only read. The
	/// token expires after the configured lifetime (60 minutes by default);
	/// there is no refresh token, so the caller signs in again. Sign-in attempts
	/// are limited per client address.
	/// </remarks>
	/// <param name="cancellationToken">Cancels the request.</param>
	/// <param name="request">The staff ID and password.</param>
	/// <returns>The access token and the signed-in staff member.</returns>
	/// <response code="200">Signed in.</response>
	/// <response code="400">The staff ID or password is missing or too long, or the JSON is malformed.</response>
	/// <response code="401">The staff ID or password is incorrect, or the staff member is inactive.</response>
	/// <response code="415">The body is not application/json.</response>
	/// <response code="429">Too many sign-in attempts from this address; try again later.</response>
	/// <response code="500">An unexpected error occurred.</response>
	[HttpPost(Name = "CreateStaffToken")]
	[EndpointSummary("Sign in as a member of staff")]
	[EnableRateLimiting(StaffTokenOptions.RateLimitPolicy)]
	[Consumes(MediaTypeNames.Application.Json)]
	[ProducesResponseType<StaffTokenResponse>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
	[ProducesResponseType<ValidationProblemDetails>(
		StatusCodes.Status400BadRequest, MediaTypeNames.Application.ProblemJson)]
	[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, MediaTypeNames.Application.ProblemJson)]
	[ProducesResponseType<ProblemDetails>(
		StatusCodes.Status415UnsupportedMediaType, MediaTypeNames.Application.ProblemJson)]
	[ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests, MediaTypeNames.Application.ProblemJson)]
	[ProducesResponseType<ProblemDetails>(
		StatusCodes.Status500InternalServerError, MediaTypeNames.Application.ProblemJson)]
	public async Task<ActionResult<StaffTokenResponse>> Create(
		StaffTokenRequest request,
		CancellationToken cancellationToken)
	{
		var staff = await staffAuthentication.AuthenticateAsync(
			request.StaffId!, request.Password!, cancellationToken);
		if (staff is null)
		{
			logger.LogWarning("A staff sign-in was refused for staff ID {StaffId}.", request.StaffId);
			// The same answer for an unknown ID, a wrong password and an
			// inactive account, so the response does not reveal which it was.
			return Problem(
				statusCode: StatusCodes.Status401Unauthorized,
				title: "The staff ID or password is incorrect.");
		}

		var role = staff.Role == DomainStaffRole.Administrator
			? ApexPostClaims.AdminRole
			: ApexPostClaims.StaffRole;
		var issued = tokens.Issue(
			[
				new Claim(ApexPostClaims.Subject, staff.Id),
				new Claim(ApexPostClaims.Role, role),
				new Claim(ApexPostClaims.Name, staff.Name),
				new Claim(ApexPostClaims.StaffRoleName, staff.Role.ToString())
			],
			options.Value.Lifetime);

		return Ok(new StaffTokenResponse(
			issued.Token,
			"Bearer",
			issued.ExpiresAtUtc,
			staff.Id,
			staff.Name,
			role,
			staff.Role.ToString()));
	}
}
