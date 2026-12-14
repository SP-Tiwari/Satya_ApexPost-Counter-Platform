using Serilog.Core;
using Serilog.Events;

namespace ApexPost.Observability;

/// <summary>
/// Replaces the value of every sensitive log property with <see cref="Mask"/>
/// before any sink sees the event: secrets (passwords, tokens, keys,
/// authorization headers, cookies, connection strings) and personal data
/// (names, phone numbers, e-mail and postal addresses). It also looks inside
/// destructured objects, dictionaries and sequences, so a request object logged
/// with <c>{@Request}</c> is masked field by field. Matching is by property
/// name, case-insensitive, ignoring underscores and hyphens.
/// </summary>
public sealed class SensitiveDataMaskingEnricher : ILogEventEnricher
{
	/// <summary>The text written in place of a sensitive value.</summary>
	public const string Mask = "***";

	private static readonly string[] SensitiveNameParts =
	[
		"password", "passwd", "secret", "token", "apikey", "authorization", "cookie",
		"signingkey", "connectionstring", "phone", "email", "recipientname", "recipientaddress",
		"sendername", "documentidentifier"
	];

	/// <summary>Whether a property with this name holds sensitive data.</summary>
	/// <param name="propertyName">The property or field name.</param>
	public static bool IsSensitive(string propertyName)
	{
		ArgumentNullException.ThrowIfNull(propertyName);
		var normalised = propertyName.Replace("_", string.Empty, StringComparison.Ordinal)
			.Replace("-", string.Empty, StringComparison.Ordinal);
		return SensitiveNameParts.Any(part => normalised.Contains(part, StringComparison.OrdinalIgnoreCase));
	}

	/// <inheritdoc />
	public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
	{
		ArgumentNullException.ThrowIfNull(logEvent);
		foreach (var (name, value) in logEvent.Properties.ToArray())
		{
			var masked = MaskValue(name, value);
			if (!ReferenceEquals(masked, value))
				logEvent.AddOrUpdateProperty(new LogEventProperty(name, masked));
		}
	}

	private static LogEventPropertyValue MaskValue(string name, LogEventPropertyValue value)
	{
		if (IsSensitive(name))
			return new ScalarValue(Mask);

		return value switch
		{
			StructureValue structure => MaskStructure(structure),
			DictionaryValue dictionary => MaskDictionary(dictionary),
			SequenceValue sequence => MaskSequence(name, sequence),
			_ => value
		};
	}

	private static StructureValue MaskStructure(StructureValue structure)
	{
		var changed = false;
		var properties = structure.Properties.Select(property =>
		{
			var masked = MaskValue(property.Name, property.Value);
			changed |= !ReferenceEquals(masked, property.Value);
			return new LogEventProperty(property.Name, masked);
		}).ToArray();
		return changed ? new StructureValue(properties, structure.TypeTag) : structure;
	}

	private static DictionaryValue MaskDictionary(DictionaryValue dictionary)
	{
		var changed = false;
		var entries = dictionary.Elements.Select(entry =>
		{
			var key = entry.Key.Value?.ToString() ?? string.Empty;
			var masked = MaskValue(key, entry.Value);
			changed |= !ReferenceEquals(masked, entry.Value);
			return new KeyValuePair<ScalarValue, LogEventPropertyValue>(entry.Key, masked);
		}).ToArray();
		return changed ? new DictionaryValue(entries) : dictionary;
	}

	private static SequenceValue MaskSequence(string name, SequenceValue sequence)
	{
		var changed = false;
		var elements = sequence.Elements.Select(element =>
		{
			var masked = element is ScalarValue ? element : MaskValue(name, element);
			changed |= !ReferenceEquals(masked, element);
			return masked;
		}).ToArray();
		return changed ? new SequenceValue(elements) : sequence;
	}
}
