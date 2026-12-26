using ZXing.Net.Maui;

namespace ApexPost.Branch.Data;

// Draws a label's QR code or Code 128 barcode (UC4) as a PNG image, with
// ZXing.Net.Maui's BarcodeGenerator (decision D1), at a fixed pixel size.
//
// Why not ZXing's BarcodeGeneratorView: on Windows that control renders once
// at 0 x 0 before layout, and for a 1-D code such as Code 128 its renderer
// then writes past the bitmap's pixel buffer, which crashes the app (found
// in Windows testing). Rendering at an explicit size avoids that path on
// both platforms.
public static class LabelImages
{
	public static async Task<ImageSource> CreateAsync(string value, BarcodeFormat format, int width, int height)
	{
		using var png = new MemoryStream();
		await BarcodeGenerator.WriteToStreamAsync(value, png, new BarcodeGeneratorOptions
		{
			Format = format,
			Width = width,
			Height = height,
			Margin = 2,
			ForegroundColor = Colors.Black,
			BackgroundColor = Colors.White
		});
		var bytes = png.ToArray();
		return ImageSource.FromStream(() => new MemoryStream(bytes));
	}
}
