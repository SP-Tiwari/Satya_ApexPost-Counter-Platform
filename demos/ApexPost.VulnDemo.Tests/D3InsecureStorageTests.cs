using System.Net;
using System.Net.Http.Json;
using ApexPost.VulnDemo.Controllers;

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
		await RememberAsync();

		var stored = await File.ReadAllTextAsync(Path.Combine(_directory, RememberedSessionController.TokenFileName));
		Assert.DoesNotContain(AccessToken, stored, StringComparison.Ordinal);
	}

	[Fact]
	public async Task Remember_NeverWritesTheTokenToTheLog()
	{
		var logs = await RememberAsync();

		Assert.DoesNotContain(logs.Messages, message => message.Contains(AccessToken, StringComparison.Ordinal));
	}

	[Fact]
	public async Task Remember_HashesThePasswordWithSaltedPbkdf2()
	{
		await RememberAsync();

		var stored = await File.ReadAllTextAsync(Path.Combine(_directory, RememberedSessionController.PasswordHashFileName));
		Assert.StartsWith("PBKDF2-SHA256$", stored, StringComparison.Ordinal);
		Assert.DoesNotContain(Password, stored, StringComparison.Ordinal);
	}

	public void Dispose()
	{
		if (Directory.Exists(_directory))
			Directory.Delete(_directory, recursive: true);
	}

	private async Task<CapturedLogs> RememberAsync()
	{
		await using var factory = new VulnDemoFactory(new Dictionary<string, string?>
		{
			["VulnDemo:Storage:Directory"] = _directory
		});
		var response = await factory.CreateClient().PostAsJsonAsync(
			"/demo/session", new RememberedSession("DEMO-STAFF-01", Password, AccessToken));
		Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
		return factory.Logs;
	}
}
