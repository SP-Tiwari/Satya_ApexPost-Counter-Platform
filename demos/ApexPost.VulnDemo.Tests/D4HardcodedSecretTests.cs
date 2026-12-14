using System.Net.Http.Json;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using ApexPost.VulnDemo.Controllers;

namespace ApexPost.VulnDemo.Tests;

// D4, hardcoded secrets: the key and the audit connection string must come from
// configuration (User Secrets or environment variables), never from source code
// or the committed appsettings.json. The test values are fictional.
public sealed class D4HardcodedSecretTests
{
	private const string ConfiguredKey = "test-only-signing-key-for-d4";

	[Fact]
	public async Task Sign_UsesTheConfiguredKey()
	{
		await using var factory = new VulnDemoFactory(new Dictionary<string, string?>
		{
			["VulnDemo:SigningKey"] = ConfiguredKey
		});

		var result = await factory.CreateClient().GetFromJsonAsync<DemoSignature>("/demo/signature?message=hello");

		var expected = Convert.ToHexString(
			HMACSHA256.HashData(Encoding.UTF8.GetBytes(ConfiguredKey), Encoding.UTF8.GetBytes("hello")));
		Assert.Equal(expected, result!.Signature);
	}

	[Fact]
	public void DemoAssembly_DeclaresNoSecretConstant()
	{
		var secrets = typeof(Program).Assembly.GetTypes()
			.SelectMany(type => type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
			.Where(field => field.IsLiteral && field.FieldType == typeof(string))
			.Where(field =>
				field.Name.EndsWith("Key", StringComparison.Ordinal) ||
				((string)field.GetRawConstantValue()!).Contains("Password=", StringComparison.OrdinalIgnoreCase))
			.Select(field => $"{field.DeclaringType!.Name}.{field.Name}")
			.ToArray();

		Assert.Empty(secrets);
	}

	[Fact]
	public void CommittedAppSettings_HoldNoPassword()
	{
		var settings = File.ReadAllText(Path.Combine(DemoProjectDirectory(), "appsettings.json"));

		Assert.DoesNotContain("Password=", settings, StringComparison.OrdinalIgnoreCase);
	}

	// The demo project's folder in the repository, found from the test output.
	private static string DemoProjectDirectory()
	{
		for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
		{
			if (File.Exists(Path.Combine(directory.FullName, "ApexPost.slnx")))
				return Path.Combine(directory.FullName, "demos", "ApexPost.VulnDemo");
		}

		throw new InvalidOperationException("The repository root (ApexPost.slnx) was not found.");
	}
}
