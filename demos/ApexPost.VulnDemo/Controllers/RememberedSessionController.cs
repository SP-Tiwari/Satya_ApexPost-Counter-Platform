using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace ApexPost.VulnDemo.Controllers;

public sealed record RememberedSession(string StaffId, string Password, string AccessToken);

public sealed class DemoStorageOptions
{
	public const string Section = "VulnDemo:Storage";

	public string Directory { get; set; } = "App_Data";
}

// D3, insecure storage: FIXED. "Remember me" for a demo staff member: keeps the
// access token and a password hash in files under VulnDemo:Storage:Directory.
// IDataProtectionProvider is registered by AddControllersWithViews (antiforgery).
[ApiController]
public sealed class RememberedSessionController(
	IOptions<DemoStorageOptions> storage,
	IDataProtectionProvider dataProtection,
	ILogger<RememberedSessionController> logger) : ControllerBase
{
	public const string TokenFileName = "access-token.txt";
	public const string PasswordHashFileName = "password-hash.txt";

	// The Data Protection purpose: only a protector created for this purpose can
	// decrypt the stored token.
	public const string TokenProtectionPurpose = "ApexPost.VulnDemo.RememberedSession.AccessToken.v1";

	// The same PBKDF2 parameters as the Week 2 StaffPasswordHasher.
	public const int Pbkdf2Iterations = 600_000;
	private const int SaltSize = 16;
	private const int HashSize = 32;

	[HttpPost("demo/session")]
	public async Task<IActionResult> Remember(RememberedSession session, CancellationToken cancellationToken)
	{
		var directory = storage.Value.Directory;
		Directory.CreateDirectory(directory);

		// Fix for D3: the token was written in plain text. It is now encrypted and
		// authenticated with ASP.NET Core Data Protection before it reaches the disk.
		var protectedToken = dataProtection.CreateProtector(TokenProtectionPurpose).Protect(session.AccessToken);
		await System.IO.File.WriteAllTextAsync(
			Path.Combine(directory, TokenFileName), protectedToken, cancellationToken);

		// Fix for D3: the token was written to the log. The log now names the
		// staff member only; the token and the password are never logged.
		if (logger.IsEnabled(LogLevel.Information))
			logger.LogInformation("Remembered the session of staff {StaffId}.", session.StaffId);

		// Fix for D3: the password was hashed with unsalted MD5. It is now a salted
		// PBKDF2-SHA256 hash with a work factor, so precomputed tables do not help.
		await System.IO.File.WriteAllTextAsync(
			Path.Combine(directory, PasswordHashFileName), HashPassword(session.Password), cancellationToken);

		return NoContent();
	}

	// "PBKDF2-SHA256$<iterations>$<salt, Base64>$<hash, Base64>", with a new random
	// salt for every hash.
	public static string HashPassword(string password)
	{
		var salt = RandomNumberGenerator.GetBytes(SaltSize);
		var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Pbkdf2Iterations, HashAlgorithmName.SHA256, HashSize);
		return $"PBKDF2-SHA256${Pbkdf2Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
	}
}
