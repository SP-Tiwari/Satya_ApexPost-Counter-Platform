namespace ApexPost.Domain;

// Reasons recorded with the analyzer suppressions that keep a deliberate design.
internal static class DesignJustifications
{
	public const string StatelessDomainObject =
		"Domain rules and services are instance objects by design: callers hold them as fields or create them with new, as in the Week 1 domain model. Making their members static would change every caller for no behavioural gain.";

	public const string AggregateReconstitution =
		"Restores a persisted aggregate from one value per stored column; a parameter object would only repeat these values.";
}
