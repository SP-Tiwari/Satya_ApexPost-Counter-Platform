using System.Text.RegularExpressions;
using ApexPost.Branch.Data;

namespace ApexPost.Branch.Behaviors;

// Own behavior 1: a tracking-number field. While staff type, it upper-cases
// the text (labels print APX- in capitals) and allows only what can still
// become APX- followed by eight digits: any other character is refused, and
// the field holds at most twelve characters. Until the value is complete it
// is shown in the error colour. It only helps the person typing: the
// ViewModel still checks the value before using it.
public sealed partial class TrackingNumberBehavior : Behavior<Entry>
{
	private const int MaximumLength = 12;

	protected override void OnAttachedTo(Entry entry)
	{
		base.OnAttachedTo(entry);
		entry.MaxLength = MaximumLength;
		entry.TextChanged += OnTextChanged;
	}

	protected override void OnDetachingFrom(Entry entry)
	{
		entry.TextChanged -= OnTextChanged;
		base.OnDetachingFrom(entry);
	}

	private void OnTextChanged(object? sender, TextChangedEventArgs e)
	{
		if (sender is not Entry entry)
			return;

		var upper = e.NewTextValue?.ToUpperInvariant() ?? string.Empty;
		if (!AllowedSoFar().IsMatch(upper))
		{
			// A character that cannot be part of APX-12345678: keep the text
			// as it was. Setting Text raises TextChanged again.
			entry.Text = e.OldTextValue;
			return;
		}
		if (upper != e.NewTextValue)
		{
			entry.Text = upper;
			return;
		}

		// A valid or empty entry goes back to the theme's colour (the implicit style).
		if (upper.Length == 0 || TrackingNumbers.IsValid(upper))
			entry.ClearValue(InputView.TextColorProperty);
		else
			entry.TextColor = (Color)Application.Current!.Resources["ErrorColor"];
	}

	// Empty, or a beginning of APX- followed by up to eight digits.
	[GeneratedRegex("^(A(P(X(-[0-9]{0,8})?)?)?)?$")]
	private static partial Regex AllowedSoFar();
}
