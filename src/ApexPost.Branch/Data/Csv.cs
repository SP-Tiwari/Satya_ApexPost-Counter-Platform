using System.Text;

namespace ApexPost.Branch.Data;

// Minimal CSV reading and writing (RFC 4180: comma separated, fields with a
// comma, quote or line break in double quotes, a quote inside doubled), for
// the end-of-day report (UC7) and the shipment import (UC5). No package:
// none is allowed for this, and the format is small.
public static class Csv
{
	public static string Line(params string?[] fields) =>
		string.Join(",", fields.Select(Escape));

	public static string Escape(string? field)
	{
		field ??= string.Empty;
		return field.IndexOfAny([',', '"', '\r', '\n']) >= 0
			? $"\"{field.Replace("\"", "\"\"")}\""
			: field;
	}

	// The records of a CSV text, each a list of fields. Quoted fields may
	// contain commas, doubled quotes and line breaks.
	public static List<List<string>> Parse(string text)
	{
		var records = new List<List<string>>();
		var record = new List<string>();
		var field = new StringBuilder();
		var quoted = false;

		for (var i = 0; i < text.Length; i++)
		{
			var c = text[i];
			if (quoted)
			{
				if (c == '"' && i + 1 < text.Length && text[i + 1] == '"')
				{
					field.Append('"');
					i++;
				}
				else if (c == '"')
					quoted = false;
				else
					field.Append(c);
				continue;
			}

			switch (c)
			{
				case '"':
					quoted = true;
					break;
				case ',':
					record.Add(field.ToString());
					field.Clear();
					break;
				case '\r':
					break;
				case '\n':
					record.Add(field.ToString());
					field.Clear();
					records.Add(record);
					record = [];
					break;
				default:
					field.Append(c);
					break;
			}
		}

		if (field.Length > 0 || record.Count > 0)
		{
			record.Add(field.ToString());
			records.Add(record);
		}
		return records;
	}
}
