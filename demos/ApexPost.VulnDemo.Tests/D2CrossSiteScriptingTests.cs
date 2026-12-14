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

	// An event-handler payload needs no <script> tag, so it is checked as well.
	[Fact]
	public async Task Greeting_EventHandlerInTheName_IsEncoded_NotAnElement()
	{
		var html = await GreetAsync("<img src=x onerror=alert('demo')>");

		Assert.DoesNotContain("<img", html, StringComparison.OrdinalIgnoreCase);
		Assert.Contains("&lt;img src=x onerror=", html, StringComparison.Ordinal);
	}

	private static async Task<string> GreetAsync(string name)
	{
		await using var factory = new VulnDemoFactory(new Dictionary<string, string?>());
		return await factory.CreateClient().GetStringAsync($"/demo/greeting?name={Uri.EscapeDataString(name)}");
	}
}
