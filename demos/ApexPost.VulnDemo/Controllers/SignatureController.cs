using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace ApexPost.VulnDemo.Controllers;

public sealed record DemoSignature(string Message, string Signature);

public sealed record DemoAuditTarget(string Server, string Database);

// D4, hardcoded secrets: FIXED. Signs a message with the demo signing key and
// names the audit database; neither connects to anything.
[ApiController]
public sealed class SignatureController(
	IOptions<DemoSecretOptions> secrets,
	IConfiguration configuration) : ControllerBase
{
	public const string AuditConnectionName = "VulnDemoAudit";

	[HttpGet("demo/signature")]
	public ActionResult<DemoSignature> Sign(string message)
	{
		// Fix for D4: the key was a constant in source code. It now comes from
		// configuration (User Secrets or an environment variable), validated at startup.
		var key = Encoding.UTF8.GetBytes(secrets.Value.SigningKey);
		var signature = Convert.ToHexString(HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(message)));
		return new DemoSignature(message, signature);
	}

	[HttpGet("demo/audit-target")]
	public ActionResult<DemoAuditTarget> AuditTarget()
	{
		// Fix for D4: the connection string, with its password, was a constant in
		// source code and in appsettings.json. It now comes only from configuration
		// outside the repository (ConnectionStrings:VulnDemoAudit).
		var connectionString = configuration.GetConnectionString(AuditConnectionName);
		if (string.IsNullOrWhiteSpace(connectionString))
		{
			return Problem(
				statusCode: StatusCodes.Status503ServiceUnavailable,
				title: "The audit database is not configured.");
		}

		var connection = new SqlConnectionStringBuilder(connectionString);
		return new DemoAuditTarget(connection.DataSource, connection.InitialCatalog);
	}
}
