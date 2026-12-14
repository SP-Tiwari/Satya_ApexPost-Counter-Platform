using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace ApexPost.Api.Security;

/// <summary>
/// Signs the API's own access tokens: the staff sign-in (POST /api/v2/auth/token)
/// and, in Development, POST /dev/token. A token is signed with the issuer,
/// audience and key the bearer scheme validates with (JwtAuthentication), so it
/// is accepted exactly like a token from dotnet user-jwts. Every token gets a
/// unique jti and is valid from the moment it is issued.
/// </summary>
/// <param name="bearerOptions">The validated options of the bearer scheme.</param>
/// <param name="timeProvider">The clock for the issue and expiry times.</param>
public sealed class AccessTokenIssuer(
	IOptionsMonitor<JwtBearerOptions> bearerOptions,
	TimeProvider timeProvider)
{
	/// <summary>Signs a token with the given claims, valid from now for <paramref name="lifetime"/>.</summary>
	/// <param name="claims">The token's claims; a jti is added.</param>
	/// <param name="lifetime">How long the token is accepted.</param>
	/// <returns>The signed token and its expiry.</returns>
	public IssuedAccessToken Issue(IEnumerable<Claim> claims, TimeSpan lifetime)
	{
		ArgumentNullException.ThrowIfNull(claims);
		ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(lifetime, TimeSpan.Zero);

		var subject = new ClaimsIdentity(claims);
		subject.AddClaim(new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")));

		var settings = JwtAuthentication.ReadTokenSettings(bearerOptions);
		var now = timeProvider.GetUtcNow();
		var expires = now.Add(lifetime);
		var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
		{
			Issuer = settings.Issuer,
			Audience = settings.Audience,
			Subject = subject,
			IssuedAt = now.UtcDateTime,
			NotBefore = now.UtcDateTime,
			Expires = expires.UtcDateTime,
			SigningCredentials = new SigningCredentials(settings.SigningKey, SecurityAlgorithms.HmacSha256)
		});
		return new IssuedAccessToken(token, expires);
	}
}

/// <summary>A signed access token and the moment it stops being accepted.</summary>
/// <param name="Token">The signed JWT.</param>
/// <param name="ExpiresAtUtc">The token's expiry (its exp claim).</param>
public sealed record IssuedAccessToken(string Token, DateTimeOffset ExpiresAtUtc);
