using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace ApexPost.VulnDemo.Controllers;

public sealed record RememberedSession(string StaffId, string Password, string AccessToken);

public sealed class DemoStorageOptions
{
	public const string Section = "VulnDemo:Storage";

	public string Directory { get; set; } = "App_Data";
}

// D3, insecure storage. "Remember me" for a demo staff member: keeps the access
// token and a password hash in files under VulnDemo:Storage:Directory.
[ApiController]
public sealed class RememberedSessionController(
	IOptions<DemoStorageOptions> storage,
	ILogger<RememberedSessionController> logger) : ControllerBase
{
	public const string TokenFileName = "access-token.txt";
	public const string PasswordHashFileName = "password-hash.txt";

	[HttpPost("demo/session")]
	public async Task<IActionResult> Remember(RememberedSession session, CancellationToken cancellationToken)
	{
		var directory = storage.Value.Directory;
		Directory.CreateDirectory(directory);

		// DELIBERATELY VULNERABLE (D3, insecure storage): the access token is
		// written to disk in plain text.
		await System.IO.File.WriteAllTextAsync(
			Path.Combine(directory, TokenFileName), session.AccessToken, cancellationToken);

		// DELIBERATELY VULNERABLE (D3, insecure storage): the access token is
		// written to the log.
		logger.LogInformation(
			"Remembered staff {StaffId} with access token {AccessToken}.", session.StaffId, session.AccessToken);

		// DELIBERATELY VULNERABLE (D3, insecure storage): the password is hashed
		// with MD5, unsalted, which is fast to reverse with precomputed tables.
		var hash = Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(session.Password)));
		await System.IO.File.WriteAllTextAsync(
			Path.Combine(directory, PasswordHashFileName), hash, cancellationToken);

		return NoContent();
	}
}
