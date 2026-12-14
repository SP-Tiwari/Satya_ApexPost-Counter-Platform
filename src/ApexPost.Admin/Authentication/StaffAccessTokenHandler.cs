using System.Net.Http.Headers;
using Microsoft.AspNetCore.Components.Authorization;

namespace ApexPost.Admin.Authentication;

/// <summary>
/// Sends the signed-in staff member's own access token with every API request,
/// as <c>Authorization: Bearer …</c>. Unlike the Week 4 console consumer's
/// BearerTokenHandler, which sends one token from configuration for the whole
/// process, this handler is scoped: each request scope (a static render) or
/// circuit (an interactive component) reads the token of its own user from the
/// authentication state, so one user's token is never sent for another. No
/// token is sent when nobody is signed in, such as for the sign-in call itself.
/// The token is never logged.
/// </summary>
/// <param name="authenticationState">The current user of this scope or circuit.</param>
public sealed class StaffAccessTokenHandler(AuthenticationStateProvider authenticationState) : DelegatingHandler
{
	/// <inheritdoc/>
	protected override async Task<HttpResponseMessage> SendAsync(
		HttpRequestMessage request,
		CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(request);
		var state = await authenticationState.GetAuthenticationStateAsync().ConfigureAwait(false);
		if (state.User.AccessToken() is { Length: > 0 } token)
			request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
		return await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
	}
}
