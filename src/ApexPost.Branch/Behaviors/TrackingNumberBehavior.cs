using ApexPost.Branch.Data;

namespace ApexPost.Branch.Behaviors;

// Own behavior 1: a tracking-number field. While staff type, it upper-cases
// the text (labels print APX- in capitals) and shows the text in the error
// colour until it matches the format, APX- and eight digits. It only helps
// the person typing: the ViewModel still checks the value before using it.
public sealed class TrackingNumberBehavior : Behavior<Entry>
{
	protected override void OnAttachedTo(Entry entry)
	{
		base.OnAttachedTo(entry);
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

		var upper = e.NewTextValue?.ToUpperInvariant();
		if (upper != e.NewTextValue)
		{
			// Setting Text raises TextChanged again, with the upper-case text.
			entry.Text = upper;
			return;
		}

		var text = TrackingNumbers.Normalize(upper);
		// A valid or empty entry goes back to the theme's colour (the implicit style).
		if (text.Length == 0 || TrackingNumbers.IsValid(text))
			entry.ClearValue(InputView.TextColorProperty);
		else
			entry.TextColor = (Color)Application.Current!.Resources["ErrorColor"];
	}
}
