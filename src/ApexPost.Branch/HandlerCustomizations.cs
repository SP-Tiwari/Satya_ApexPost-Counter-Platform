using Microsoft.Maui.Handlers;
#if ANDROID
using Microsoft.Maui.Platform;
#endif

namespace ApexPost.Branch;

// Three handler customisations through the handler's property mapper. Each one
// adds an entry to a control's mapper (AppendToMapping), so MAUI runs it for
// every control of that type, right after its own update of the same
// property. The platform code is compiled only for its own platform (#if).
public static class HandlerCustomizations
{
	public static void Apply()
	{
		// 1. Android: no underline under text fields. The native EditText
		//    (behind Entry, and behind Picker) draws its background as a
		//    coloured underline; it is replaced by a rounded box filled with
		//    the field's own background colour. It is attached to the
		//    Background entry, so it runs again when the theme changes that
		//    colour.
		EntryHandler.Mapper.AppendToMapping(nameof(IView.Background), (handler, entry) =>
		{
#if ANDROID
			handler.PlatformView.Background = RoundedBox(handler.PlatformView.Context!, entry.Background);
#endif
		});
		PickerHandler.Mapper.AppendToMapping(nameof(IView.Background), (handler, picker) =>
		{
#if ANDROID
			handler.PlatformView.Background = RoundedBox(handler.PlatformView.Context!, picker.Background);
#endif
		});

		// 2. Windows: the native WinUI TextBox behind every Entry gets the
		//    app's look: rounder corners, matching the cards and Android's
		//    rounded fields, and selected text highlighted in the ApexPost navy
		//    instead of the Windows accent colour.
		EntryHandler.Mapper.AppendToMapping("ApexPostTextBoxStyle", (handler, entry) =>
		{
#if WINDOWS
			handler.PlatformView.CornerRadius = new Microsoft.UI.Xaml.CornerRadius(8);
			handler.PlatformView.SelectionHighlightColor =
				new Microsoft.UI.Xaml.Media.SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 0x0B, 0x3D, 0x91));
#endif
		});

		// 3. Week 9, the Editor (new this week: the intake notes, UC2). It
		//    gets the same look as the Entry fields on both platforms: on
		//    Android the native EditText's underline is replaced by the
		//    rounded box, and text starts at the top of the multi-line field
		//    (Android centres it vertically by default); on Windows the native
		//    TextBox gets the rounder corners and the navy selection.
		EditorHandler.Mapper.AppendToMapping(nameof(IView.Background), (handler, editor) =>
		{
#if ANDROID
			handler.PlatformView.Background = RoundedBox(handler.PlatformView.Context!, editor.Background);
			handler.PlatformView.Gravity = Android.Views.GravityFlags.Top | Android.Views.GravityFlags.Start;
#elif WINDOWS
			handler.PlatformView.CornerRadius = new Microsoft.UI.Xaml.CornerRadius(8);
			handler.PlatformView.SelectionHighlightColor =
				new Microsoft.UI.Xaml.Media.SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 0x0B, 0x3D, 0x91));
#endif
		});
	}

#if ANDROID
	private static Android.Graphics.Drawables.GradientDrawable RoundedBox(Android.Content.Context context, Paint? background)
	{
		var box = new Android.Graphics.Drawables.GradientDrawable();
		box.SetCornerRadius(context.ToPixels(8));
		box.SetColor((background as SolidPaint)?.Color?.ToPlatform() ?? Android.Graphics.Color.Transparent);
		return box;
	}
#endif
}
