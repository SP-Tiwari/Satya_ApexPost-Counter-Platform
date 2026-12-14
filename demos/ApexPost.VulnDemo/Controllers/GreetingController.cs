using Microsoft.AspNetCore.Mvc;

namespace ApexPost.VulnDemo.Controllers;

public sealed record GreetingModel(string Name);

// D2, cross-site scripting. The page greets the name from the query string;
// the vulnerable output is in Views/Greeting/Index.cshtml.
public sealed class GreetingController : Controller
{
	[HttpGet("demo/greeting")]
	public IActionResult Index(string? name) =>
		View(new GreetingModel(string.IsNullOrWhiteSpace(name) ? "guest" : name));
}
