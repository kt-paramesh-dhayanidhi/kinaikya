using System.Text;

namespace KinAikya.Infrastructure.Statements;

/// <summary>
/// A small CSV reader: quoted fields, doubled quotes, commas and line breaks inside quotes. A quote opens a quoted field only at the
/// start of the field, so an inch mark in a narration is plain text.
/// </summary>
internal static class CsvTable
{
    /// <summary>Returns null when the file ends inside a quoted field: it is cut off or malformed.</summary>
    public static List<IReadOnlyList<string>>? Read(string text)
    {
        var records = new List<IReadOnlyList<string>>();
        var cells = new List<string>();
        var field = new StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (inQuotes)
            {
                if (c == '"' && i + 1 < text.Length && text[i + 1] == '"')
                {
                    field.Append('"');
                    i++;
                }
                else if (c == '"')
                {
                    inQuotes = false;
                }
                else
                {
                    field.Append(c);
                }
            }
            else if (c == '"' && field.Length == 0)
            {
                inQuotes = true;
            }
            else if (c == ',')
            {
                cells.Add(field.ToString());
                field.Clear();
            }
            else if (c == '\n' || c == '\r')
            {
                if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
                    i++;
                cells.Add(field.ToString());
                field.Clear();
                records.Add(cells);
                cells = [];
            }
            else
            {
                field.Append(c);
            }
        }

        if (inQuotes)
            return null;

        if (field.Length > 0 || cells.Count > 0)
        {
            cells.Add(field.ToString());
            records.Add(cells);
        }

        return records;
    }
}
