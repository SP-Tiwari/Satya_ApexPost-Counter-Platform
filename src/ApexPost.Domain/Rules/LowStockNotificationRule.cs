using System.Diagnostics.CodeAnalysis;
namespace ApexPost.Domain.Rules;

[SuppressMessage("Performance", "CA1822:Mark members as static", Justification = DesignJustifications.StatelessDomainObject)]
[SuppressMessage("Minor Code Smell", "S2325:Methods and properties that don't access instance data should be static", Justification = DesignJustifications.StatelessDomainObject)]
public sealed class LowStockNotificationRule
{
	public LowStockNotification? Evaluate(BranchStock branchStock, int threshold)
	{
		ArgumentNullException.ThrowIfNull(branchStock);

		if (threshold < 0)
			throw new ArgumentOutOfRangeException(
				nameof(threshold), "Low-stock threshold cannot be negative.");

		return branchStock.Quantity <= threshold
			? new LowStockNotification(
				branchStock.BranchCode,
				branchStock.ProductSku,
				branchStock.Quantity,
				threshold)
			: null;
	}
}
