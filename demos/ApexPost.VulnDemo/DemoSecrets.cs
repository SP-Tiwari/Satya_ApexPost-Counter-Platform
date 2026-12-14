namespace ApexPost.VulnDemo;

// D4, hardcoded secrets. Both values are FICTIONAL: they were never used by any
// real system and grant access to nothing.
internal static class DemoSecrets
{
	// DELIBERATELY VULNERABLE (D4, hardcoded secret): a signing key in source code.
	public const string SigningKey = "DEMO-ONLY-7Qm2Vx9Lp4Rt8Wz1Kc6Nh3Bd5Fj0SgYe";

	// DELIBERATELY VULNERABLE (D4, hardcoded secret): a database password in a
	// connection string in source code.
	public const string AuditConnectionString =
		"Server=demo-sql.apexpost.example;Database=VulnDemoAudit;User Id=vulndemo_app;Password=DEMO-ONLY-Kx7Rq2Lm9Pz4;Encrypt=True";
}
