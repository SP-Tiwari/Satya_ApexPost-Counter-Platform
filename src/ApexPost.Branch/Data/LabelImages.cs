using System.Buffers.Binary;
using ZXing;
using ZXing.Common;

namespace ApexPost.Branch.Data;

// Draws a label's QR code or Code 128 barcode (UC4) as a black and white
// bitmap image, from the modules ZXing encodes (decision D1), at a fixed
// pixel size.
//
// Why not ZXing.Net.Maui's own drawing: on Windows both of its ways fail
// (found in testing). BarcodeGeneratorView renders once at 0 x 0 before
// layout, and for a 1-D code such as Code 128 it then writes past the bitmap's
// pixel buffer, which crashes the app. BarcodeGenerator.WriteToStreamAsync can
// leave the UI thread and then read a bitmap that only the UI thread may use,
// so the codes were missing on most openings. Writing the pixels here needs no
// platform bitmap and no particular thread.
public static class LabelImages
{
	// A BMP file with 1 bit per pixel: a 14-byte file header, a 40-byte image
	// header and a palette of two colours, then the rows.
	private const int HeaderSize = 62;

	public static ImageSource Create(string value, BarcodeFormat format, int width, int height)
	{
		var matrix = new MultiFormatWriter().encode(value, format, width, height, new Dictionary<EncodeHintType, object> { [EncodeHintType.MARGIN] = 2 });
		var bitmap = ToBitmap(matrix);
		return ImageSource.FromStream(() => new MemoryStream(bitmap));
	}

	private static byte[] ToBitmap(BitMatrix matrix)
	{
		// Each row is padded to a multiple of 4 bytes.
		var rowSize = (matrix.Width + 31) / 32 * 4;
		var file = new byte[HeaderSize + rowSize * matrix.Height];
		void Write(int offset, int number) => BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(offset), number);

		file[0] = (byte)'B';
		file[1] = (byte)'M';
		Write(2, file.Length);
		Write(10, HeaderSize);
		Write(14, 40);
		Write(18, matrix.Width);
		Write(22, -matrix.Height); // Negative: the top row comes first.
		file[26] = 1; // Colour planes.
		file[28] = 1; // Bits per pixel.
		Write(54, 0x00FFFFFF); // Colour 0: white. Colour 1 stays black.

		for (var y = 0; y < matrix.Height; y++)
			for (var x = 0; x < matrix.Width; x++)
				if (matrix[x, y])
					file[HeaderSize + y * rowSize + x / 8] |= (byte)(0x80 >> (x % 8));

		return file;
	}
}
