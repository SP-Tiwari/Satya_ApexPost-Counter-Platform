using ApexPost.VulnDemo;
using ApexPost.VulnDemo.Controllers;

// VULNERABILITY DEMO: Week 6 A2, week6-vuln-demo branch only. Never merge. Four
// labelled examples (D1-D4), one per category of the brief, each fixed in its own
// commit; the vulnerable versions stay in the branch history. See demos/README.md.
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddOptions<DemoStorageOptions>()
	.BindConfiguration(DemoStorageOptions.Section);
// D4: the signing key comes from configuration and must be present at startup.
builder.Services.AddOptions<DemoSecretOptions>()
	.BindConfiguration(DemoSecretOptions.Section)
	.ValidateDataAnnotations()
	.ValidateOnStart();

var app = builder.Build();

// The demo must never run anywhere but a developer's machine.
if (!app.Environment.IsDevelopment())
	throw new InvalidOperationException("The vulnerability demo runs in the Development environment only.");

app.MapControllers();

await app.RunAsync();
