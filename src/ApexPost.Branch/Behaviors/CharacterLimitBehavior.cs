namespace ApexPost.Branch.Behaviors;

// Own behavior 2: a character limit for a text field (the intake notes, UC2,
// which also go into the end-of-day CSV). It stops typing at Limit
// characters, and turns the text to the error colour in the last tenth, so
// staff see the limit coming.
public sealed class CharacterLimitBehavior : Behavior<InputView>
{
	public int Limit { get; set; } = 200;

	protected override void OnAttachedTo(InputView input)
	{
		base.OnAttachedTo(input);
		input.MaxLength = Limit;
		input.TextChanged += OnTextChanged;
	}

	protected override void OnDetachingFrom(InputView input)
	{
		input.TextChanged -= OnTextChanged;
		base.OnDetachingFrom(input);
	}

	private void OnTextChanged(object? sender, TextChangedEventArgs e)
	{
		if (sender is not InputView input)
			return;

		var length = e.NewTextValue?.Length ?? 0;
		// Back to the theme's colour (the implicit style) below the warning zone.
		if (length >= Limit * 0.9)
			input.TextColor = (Color)Application.Current!.Resources["ErrorColor"];
		else
			input.ClearValue(InputView.TextColorProperty);
	}
}
