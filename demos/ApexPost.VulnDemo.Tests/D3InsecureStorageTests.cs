using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using ApexPost.VulnDemo.Controllers;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;

namespace ApexPost.VulnDemo.Tests;

// D3, insecure storage: the remembered session must keep the access token
// encrypted, out of the log, and the password only as a salted PBKDF2 hash.
// The values are fictional.
public sealed class D3InsecureStorageTests : IDisposable
{
	private const string AccessToken = "demo-access-token-0f3c9a7e";
	private const string Password = "demo-password-not-real";

	private readonly string _directory =
		Path.Combine(Path.GetTempPath(), "ApexPost.VulnDemo.Tests", Guid.NewGuid().ToString("N"));

	[Fact]
	public async Task Remember_StoresTheToken_NotInPlainText()
	{
		await using var factory = CreateFactory();
		await RememberAsync(factory);

		var stored = await ReadStoredAsync(RememberedSessionController.TokenFileName);
		Assert.DoesNotContain(AccessToken, stored, StringComparison.Ordinal);
	}

	// The token is encrypted, not lost: the app's own protector reads it back.
	[Fact]
	public async Task Remember_StoredToken_IsReadableOnlyThroughDataProtection()
	{
		await using var factory = CreateFactory();
		await RememberAsync(factory);

		var stored = await ReadStoredAsync(RememberedSessionController.TokenFileName);
		var protector = factory.Services.GetRequiredService<IDataProtectionProvider>()
			.CreateProtector(RememberedSessionController.TokenProtectionPurpose);
		Assert.Equal(AccessToken, protector.Unprotect(stored));
	}

	[Fact]
	public async Task Remember_NeverWritesTheTokenToTheLog()
	{
		await using var factory = CreateFactory();
		await RememberAsync(factory);

		Assert.Contains(factory.Logs.Messages, message => message.Contains("DEMO-STAFF-01", StringComparison.Ordinal));
		Assert.DoesNotContain(factory.Logs.Messages, message => message.Contains(AccessToken, StringComparison.Ordinal));
		Assert.DoesNotContain(factory.Logs.Messages, message => message.Contains(Password, StringComparison.Ordinal));
	}

	[Fact]
	public async Task Remember_HashesThePasswordWithSaltedPbkdf2()
	{
		await using var factory = CreateFactory();
		await RememberAsync(factory);

		var stored = await ReadStoredAsync(RememberedSessionController.PasswordHashFileName);
		Assert.StartsWith("PBKDF2-SHA256$", stored, StringComparison.Ordinal);
		Assert.DoesNotContain(Password, stored, StringComparison.Ordinal);
	}

	// A real salted PBKDF2 hash: a new salt each time, and the stored hash is
	// reproduced from the password, the salt and the iteration count.
	[Fact]
	public void HashPassword_UsesANewSaltEachTime_AndCanBeVerified()
	{
		var first = RememberedSessionController.HashPassword(Password);
		var second = RememberedSessionController.HashPassword(Password);

		Assert.NotEqual(first, second);
		var parts = first.Split('$');
		Assert.Equal(4, parts.Length);
		Assert.Equal(RememberedSessionController.Pbkdf2Iterations, int.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture));
		var salt = Convert.FromBase64String(parts[2]);
		var expected = Rfc2898DeriveBytes.Pbkdf2(Password, salt, RememberedSessionController.Pbkdf2Iterations, HashAlgorithmName.SHA256, 32);
		Assert.Equal(Convert.ToBase64String(expected), parts[3]);
	}

	public void Dispose()
	{
		if (Directory.Exists(_directory))
			Directory.Delete(_directory, recursive: true);
	}

	private VulnDemoFactory CreateFactory() =>
		new(new Dictionary<string, string?> { ["VulnDemo:Storage:Directory"] = _directory });

	private static async Task RememberAsync(VulnDemoFactory factory)
	{
		var response = await factory.CreateClient().PostAsJsonAsync(
			"/demo/session", new RememberedSession("DEMO-STAFF-01", Password, AccessToken));
		Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
	}

	private Task<string> ReadStoredAsync(string fileName) =>
		File.ReadAllTextAsync(Path.Combine(_directory, fileName));
}
