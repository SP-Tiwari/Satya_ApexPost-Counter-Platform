using System.ComponentModel.DataAnnotations;

namespace ApexPost.Api.Security;

/// <summary>
/// Week 6: the staff sign-in, POST /api/v2/auth/token. Bound from the
/// Authentication:StaffTokens section and checked at startup.
/// </summary>
public sealed class StaffTokenOptions
{
	/// <summary>The configuration section these options are bound from.</summary>
	public const string ConfigurationSection = "Authentication:StaffTokens";

	/// <summary>The rate limiter policy on the sign-in endpoint.</summary>
	public const string RateLimitPolicy = "staff-token";

	/// <summary>How long an issued token is accepted. 1 to 480 minutes; 60 by default.</summary>
	[Range(1, 480)]
	public int LifetimeMinutes { get; set; } = 60;

	/// <summary>Sign-in attempts allowed per client address in each window. 5 by default.</summary>
	[Range(1, 1000)]
	public int PermitLimit { get; set; } = 5;

	/// <summary>The length of the rate limit window, in seconds. 60 by default.</summary>
	[Range(1, 3600)]
	public int WindowSeconds { get; set; } = 60;

	/// <summary>The token lifetime as a time span.</summary>
	public TimeSpan Lifetime => TimeSpan.FromMinutes(LifetimeMinutes);
}
