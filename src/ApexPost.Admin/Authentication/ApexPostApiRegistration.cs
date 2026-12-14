using ApexPost.Client;

namespace ApexPost.Admin.Authentication;

/// <summary>
/// Registers the generated Week 4 client (<see cref="ApexPostApiClient"/>) as the
/// panel's only way to reach data.
/// </summary>
/// <remarks>
/// The client is scoped, with a <see cref="StaffAccessTokenHandler"/> from the
/// same scope in front of the pooled connection handler from
/// IHttpClientFactory. A handler added with AddHttpMessageHandler would be
/// created in the factory's own scope, where it cannot see the user of an
/// interactive circuit; building the pipeline here keeps the user's scope and
/// still reuses the factory's pooled, recycled connections.
/// </remarks>
public static class ApexPostApiRegistration
{
	/// <summary>The configuration key of the API's base address.</summary>
	public const string BaseUrlKey = "ApexPostApi:BaseUrl";

	/// <summary>The named HttpClient whose primary handler the factory pools.</summary>
	public const string HttpClientName = "ApexPostApi";

	/// <summary>Registers <see cref="IApexPostApiClient"/> for the signed-in user.</summary>
	/// <param name="services">The services.</param>
	/// <param name="configuration">Holds <see cref="BaseUrlKey"/>.</param>
	public static IServiceCollection AddApexPostApi(this IServiceCollection services, IConfiguration configuration)
	{
		ArgumentNullException.ThrowIfNull(configuration);
		if (!Uri.TryCreate(configuration[BaseUrlKey], UriKind.Absolute, out var baseAddress)
			|| baseAddress.Scheme != Uri.UriSchemeHttps)
		{
			throw new InvalidOperationException(
				$"{BaseUrlKey} must be an absolute https URL, such as https://localhost:7280/. " +
				"The panel sends access tokens to it, so plain HTTP is refused.");
		}

		services.AddHttpClient(HttpClientName);
		services.AddScoped<StaffAccessTokenHandler>();
		services.AddScoped<IApexPostApiClient>(provider =>
		{
			var handler = provider.GetRequiredService<StaffAccessTokenHandler>();
			handler.InnerHandler = provider.GetRequiredService<IHttpMessageHandlerFactory>().CreateHandler(HttpClientName);
			// The handler belongs to the scope, which disposes it; the pooled
			// inner handler outlives both.
			var http = new HttpClient(handler, disposeHandler: false)
			{
				BaseAddress = baseAddress,
				Timeout = TimeSpan.FromSeconds(30)
			};
			return new ApexPostApiClient(http);
		});
		return services;
	}
}
