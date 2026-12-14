using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;

namespace ApexPost.Admin.Authentication;

/// <summary>
/// The authentication state of an interactive (circuit) component. A circuit
/// keeps the user it started with, so the cookie check in
/// <see cref="StaffSessionValidation"/> never runs again while it is open.
/// This provider re-checks the API token's expiry every minute; once it has
/// expired the user becomes anonymous, and the router sends them to the
/// sign-in page. In a static render it behaves like the default provider.
/// </summary>
/// <param name="timeProvider">The clock.</param>
/// <param name="loggerFactory">Required by the base class.</param>
public sealed class TokenExpiryAuthenticationStateProvider(
	TimeProvider timeProvider,
	ILoggerFactory loggerFactory) : RevalidatingServerAuthenticationStateProvider(loggerFactory)
{
	/// <inheritdoc/>
	protected override TimeSpan RevalidationInterval => TimeSpan.FromMinutes(1);

	/// <inheritdoc/>
	protected override Task<bool> ValidateAuthenticationStateAsync(
		AuthenticationState authenticationState,
		CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(authenticationState);
		return Task.FromResult(!authenticationState.User.HasExpiredToken(timeProvider.GetUtcNow()));
	}
}
