using ApexPost.Admin.Authentication;
using ApexPost.Admin.Components;
using ApexPost.Admin.Security;
using ApexPost.Observability;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;

// Week 6 Part B: the ApexPost admin panel. Composition root; see ADMIN-PANEL.md.
var builder = WebApplication.CreateBuilder(args);

// Week 6 A5: Serilog (masked, console and rolling file) and OpenTelemetry.
// The API calls carry the W3C traceparent header, so a page request, the
// API request it causes and that request's SQL calls form one trace.
builder.AddApexPostObservability("ApexPost.Admin");

builder.Services.AddSingleton(TimeProvider.System);

// Pages render on the server. Most are static server-side rendering; the
// delete confirmation is an Interactive Server component.
builder.Services.AddRazorComponents()
	.AddInteractiveServerComponents();

// Sign-in state is an encrypted, HttpOnly, Secure, SameSite=Strict cookie that
// holds the API access token (StaffPrincipal). It lives exactly as long as
// the token: the cookie's expiry is set from the token at sign-in, and every
// request re-checks the token's expiry. There is no sliding renewal, because
// the token itself cannot be renewed without signing in again.
builder.Services
	.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
	.AddCookie(options =>
	{
		options.Cookie.Name = "__Host-ApexPostAdmin";
		options.Cookie.HttpOnly = true;
		options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
		options.Cookie.SameSite = SameSiteMode.Strict;
		options.Cookie.Path = "/";
		options.LoginPath = "/login";
		options.AccessDeniedPath = "/access-denied";
		options.SlidingExpiration = false;
		options.Events.OnValidatePrincipal = StaffSessionValidation.ValidatePrincipalAsync;
	});
builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<AuthenticationStateProvider, TokenExpiryAuthenticationStateProvider>();

// The API is the panel's only backend, through the generated Week 4 client,
// with the signed-in user's own token on each request.
builder.Services.AddApexPostApi(builder.Configuration);

var app = builder.Build();

app.UseApexPostRequestLogging();
if (!app.Environment.IsDevelopment())
{
	app.UseExceptionHandler("/error", createScopeForErrors: true);
	app.UseHsts();
}
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();
// Every form post (the sign-in, the shipment forms and the sign-out) must carry
// the antiforgery token rendered with the form.
app.UseAntiforgery();
// A sign-in form whose token no longer matches (rendered before the user signed
// in elsewhere, or before the session ended) is redirected, never processed.
app.UseMiddleware<StaleSignInFormMiddleware>();

app.MapStaticAssets();
app.MapRazorComponents<App>()
	.AddInteractiveServerRenderMode();

// Sign-out is a POST from the form in the layout, never a GET, so another site
// cannot sign a user out with a link or an image, and it requires the
// antiforgery token like every other form. The antiforgery middleware only
// records the result for endpoints that bind a form; this one binds nothing,
// so it checks the token itself.
app.MapPost("/logout", async Task<Results<RedirectHttpResult, BadRequest>> (HttpContext context, IAntiforgery antiforgery) =>
{
	if (!await antiforgery.IsRequestValidAsync(context))
		return TypedResults.BadRequest();
	await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
	return TypedResults.LocalRedirect("/login?reason=signed-out");
});

// The tests start this host with WebApplicationFactory<Program>; since
// ASP.NET Core 10 the generated Program class is public, so no partial
// declaration is needed (ASP0027).
await app.RunAsync();
