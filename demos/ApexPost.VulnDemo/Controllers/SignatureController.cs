using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace ApexPost.VulnDemo.Controllers;

public sealed record DemoSignature(string Message, string Signature);

public sealed record DemoAuditTarget(string Server, string Database);

// D4, hardcoded secrets. Signs a message with the demo signing key and names
// the audit database; neither connects to anything.
[ApiController]
public sealed class SignatureController : ControllerBase
{
	[HttpGet("demo/signature")]
	public ActionResult<DemoSignature> Sign(string message)
	{
		// DELIBERATELY VULNERABLE (D4, hardcoded secret): the key comes from
		// source code (DemoSecrets), not from configuration.
		var key = Encoding.UTF8.GetBytes(DemoSecrets.SigningKey);
		var signature = Convert.ToHexString(HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(message)));
		return new DemoSignature(message, signature);
	}

	[HttpGet("demo/audit-target")]
	public ActionResult<DemoAuditTarget> AuditTarget()
	{
		// DELIBERATELY VULNERABLE (D4, hardcoded secret): the connection string,
		// with its password, comes from source code.
		var connection = new SqlConnectionStringBuilder(DemoSecrets.AuditConnectionString);
		return new DemoAuditTarget(connection.DataSource, connection.InitialCatalog);
	}
}
