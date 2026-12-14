using System.ComponentModel.DataAnnotations;

namespace ApexPost.VulnDemo;

// D4, hardcoded secrets: FIXED. The signing key was a constant in source code
// (DemoSecrets.cs, removed). It is now read from configuration: User Secrets in
// Development (dotnet user-secrets set "VulnDemo:SigningKey" "<value>") or the
// environment variable VulnDemo__SigningKey. The app refuses to start without it
// (ValidateOnStart in Program.cs). The removed values were fictional and never
// used by any real system, so there was nothing to rotate.
public sealed class DemoSecretOptions
{
	public const string Section = "VulnDemo";

	[Required(AllowEmptyStrings = false)]
	[MinLength(16)]
	public string SigningKey { get; set; } = string.Empty;
}
