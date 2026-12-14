
namespace ApexPost.Domain.ValueObjects;

public sealed record Dimensions
{
	public decimal LengthCm { get; }
	public decimal WidthCm { get; }
	public decimal HeightCm { get; }

	public Dimensions(decimal lengthCm, decimal widthCm, decimal heightCm)
	{
		ArgumentOutOfRangeException.ThrowIfNegativeOrZero(lengthCm);
		ArgumentOutOfRangeException.ThrowIfNegativeOrZero(widthCm);
		ArgumentOutOfRangeException.ThrowIfNegativeOrZero(heightCm);

		LengthCm = lengthCm;
		WidthCm = widthCm;
		HeightCm = heightCm;
	}
}
