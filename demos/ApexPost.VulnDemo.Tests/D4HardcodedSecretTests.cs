using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using ApexPost.VulnDemo.Controllers;
using Microsoft.Extensions.Options;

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

	// Without a key the app does not start, instead of falling back to a built-in one.
	[Fact]
	public void App_WithoutASigningKey_RefusesToStart()
	{
		using var factory = new VulnDemoFactory(new Dictionary<string, string?>
		{
			["VulnDemo:SigningKey"] = ""
		});

		var exception = Assert.ThrowsAny<Exception>(() => factory.CreateClient());

		var validation = FindInChain<OptionsValidationException>(exception);
		Assert.NotNull(validation);
		Assert.Contains("SigningKey", validation.Message, StringComparison.Ordinal);
	}

	[Fact]
	public async Task AuditTarget_ReadsTheConnectionStringFromConfiguration()
	{
		await using var factory = new VulnDemoFactory(new Dictionary<string, string?>
		{
			["ConnectionStrings:VulnDemoAudit"] = "Server=audit-test.apexpost.example;Database=AuditTest;Integrated Security=True"
		});

		var target = await factory.CreateClient().GetFromJsonAsync<DemoAuditTarget>("/demo/audit-target");

		Assert.Equal(new DemoAuditTarget("audit-test.apexpost.example", "AuditTest"), target);
	}

	[Fact]
	public async Task AuditTarget_WithoutConfiguration_Returns503_InsteadOfABuiltInValue()
	{
		await using var factory = new VulnDemoFactory(new Dictionary<string, string?>
		{
			["ConnectionStrings:VulnDemoAudit"] = ""
		});

		var response = await factory.CreateClient().GetAsync("/demo/audit-target");

		Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
	}

	[Fact]
	public void DemoAssembly_DeclaresNoSecretConstant()
	{
		// Only the demo's own types: the ApexPost.VulnDemo namespaces and the global
		// namespace, which holds Program (top-level statements). Coverage collection
		// (coverlet) adds a hit tracker type to the instrumented assembly under its
		// own namespace; it is not application code and must not be reported as a
		// secret.
		var applicationTypes = typeof(Program).Assembly.GetTypes()
			.Where(type => type.Namespace is null ||
				type.Namespace == "ApexPost.VulnDemo" ||
				type.Namespace.StartsWith("ApexPost.VulnDemo.", StringComparison.Ordinal))
			.ToArray();

		// Guard: the filter must still cover the application, so the check below
		// cannot pass by scanning nothing.
		Assert.Contains(typeof(Program), applicationTypes);
		Assert.Contains(typeof(SignatureController), applicationTypes);

		var secrets = applicationTypes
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

	private static T? FindInChain<T>(Exception? exception) where T : Exception
	{
		for (; exception is not null; exception = exception.InnerException)
		{
			if (exception is T match)
				return match;
			if (exception is AggregateException aggregate)
				return aggregate.InnerExceptions.Select(FindInChain<T>).FirstOrDefault(found => found is not null);
		}

		return null;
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
