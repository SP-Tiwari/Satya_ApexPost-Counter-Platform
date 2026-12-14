using System.Net;

namespace ApexPost.Web.IntegrationTests;

// SECURITY-FINDINGS.md F1-F3 (CA5395): the read-only Home actions declare
// [HttpGet], so they answer GET and refuse every other method with 405.
public sealed class HomeControllerHttpMethodTests : IAsyncDisposable
{
	private readonly WebApplicationFactory<Program> _factory = new ApexPostWebApplicationFactory();

	public ValueTask DisposeAsync() => _factory.DisposeAsync();

	[Theory]
	[InlineData("/")]
	[InlineData("/Home/Privacy")]
	[InlineData("/Home/Error")]
	public async Task ReadOnlyHomeActions_RefuseAPost(string path)
	{
		var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

		using var response = await client.PostAsync(path, new FormUrlEncodedContent([]));

		Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
	}

	[Theory]
	[InlineData("/")]
	[InlineData("/Home/Privacy")]
	public async Task ReadOnlyHomeActions_StillAnswerAGet(string path)
	{
		var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

		using var response = await client.GetAsync(path);

		Assert.Equal(HttpStatusCode.OK, response.StatusCode);
	}
}
