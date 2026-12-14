using ApexPost.VulnDemo.Controllers;

// DELIBERATELY VULNERABLE DEMO: Week 6 A2, week6-vuln-demo branch only. Never
// merge. Four labelled examples (D1-D4), one per category of the brief; see
// demos/README.md.
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddOptions<DemoStorageOptions>()
	.BindConfiguration(DemoStorageOptions.Section);

var app = builder.Build();

// The demo must never run anywhere but a developer's machine.
if (!app.Environment.IsDevelopment())
	throw new InvalidOperationException("The vulnerability demo runs in the Development environment only.");

app.MapControllers();

await app.RunAsync();
