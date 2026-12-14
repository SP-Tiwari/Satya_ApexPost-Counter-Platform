using Microsoft.AspNetCore.Components.Forms;

namespace ApexPost.Admin.ApiErrors;

/// <summary>
/// Shows the API's 400 ValidationProblemDetails next to the form fields they
/// belong to. The API names a field by its request property (such as
/// RecipientPhone, in any case) or, for malformed JSON, by a JSON path such as
/// $.weightKg; an error that matches no field of the form is shown in the
/// form's summary.
/// </summary>
public static class ApiValidation
{
	/// <summary>Adds the problem's field errors to the form.</summary>
	/// <param name="messages">The form's validation message store.</param>
	/// <param name="context">The form's edit context.</param>
	/// <param name="problem">The API problem.</param>
	public static void Apply(ValidationMessageStore messages, EditContext context, ApiProblem problem)
	{
		ArgumentNullException.ThrowIfNull(messages);
		ArgumentNullException.ThrowIfNull(context);
		ArgumentNullException.ThrowIfNull(problem);

		var properties = context.Model.GetType().GetProperties().Select(property => property.Name).ToArray();
		foreach (var (key, errors) in problem.FieldErrors)
		{
			var name = key.StartsWith("$.", StringComparison.Ordinal) ? key[2..] : key;
			var property = properties.FirstOrDefault(candidate => string.Equals(candidate, name, StringComparison.OrdinalIgnoreCase));
			var field = property is null ? new FieldIdentifier(context.Model, string.Empty) : context.Field(property);
			messages.Add(field, errors);
		}
		context.NotifyValidationStateChanged();
	}
}
