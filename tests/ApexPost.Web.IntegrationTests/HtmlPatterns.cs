using System.Text.RegularExpressions;

namespace ApexPost.Web.IntegrationTests;

// Source-generated patterns that read values the server rendered into a page.
internal static partial class HtmlPatterns
{
	// The antiforgery token of the first form on the page.
	[GeneratedRegex("name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"")]
	public static partial Regex AntiforgeryToken();

	// The transaction ID the sale form was rendered with.
	[GeneratedRegex("name=\"TransactionId\"[^>]*value=\"([A-Fa-f0-9-]+)\"")]
	public static partial Regex TransactionId();

	// The fingerprinted path of the site script.
	[GeneratedRegex("<script src=\"(/js/site\\.js[^\"]*)\"")]
	public static partial Regex SiteScript();
}
