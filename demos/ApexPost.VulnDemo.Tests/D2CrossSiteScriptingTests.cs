namespace ApexPost.VulnDemo.Tests;

// D2, cross-site scripting: the greeting page must encode the name.
public sealed class D2CrossSiteScriptingTests
{
	private const string Payload = "<script>alert('demo')</script>";

	[Fact]
	public async Task Greeting_PlainName_IsShown()
	{
		var html = await GreetAsync("Asha");

		Assert.Contains("Hello, Asha!", html, StringComparison.Ordinal);
	}

	[Fact]
	public async Task Greeting_ScriptInTheName_IsEncoded_NotExecutable()
	{
		var html = await GreetAsync(Payload);

		Assert.DoesNotContain("<script>", html, StringComparison.OrdinalIgnoreCase);
		Assert.Contains("&lt;script&gt;", html, StringComparison.Ordinal);
	}

	private static async Task<string> GreetAsync(string name)
	{
		await using var factory = new VulnDemoFactory(new Dictionary<string, string?>());
		return await factory.CreateClient().GetStringAsync($"/demo/greeting?name={Uri.EscapeDataString(name)}");
	}
}
