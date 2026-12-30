namespace KinAikya.Application.Features.Statements;

/// <summary>A parsed row together with its duplicate key (ADR 0004), so the caller can remember the key once the row is stored.</summary>
public sealed record KeyedRow(ParsedTransaction Row, string Key);

/// <summary>
/// Picks the rows of an upload that are not already known (BR-07). Pure: the caller supplies the keys already stored for the account.
/// Re-uploading the same file returns nothing; an overlapping statement returns only its new rows.
/// </summary>
public static class DuplicateFilter
{
    public static IReadOnlyList<KeyedRow> NewRows(
        string accountScope, IReadOnlySet<string> existingKeys, IReadOnlyList<ParsedTransaction> rows)
    {
        var keys = TransactionKeys.DuplicateKeys(accountScope, rows);
        var fresh = new List<KeyedRow>();
        for (var i = 0; i < rows.Count; i++)
        {
            if (!existingKeys.Contains(keys[i]))
                fresh.Add(new KeyedRow(rows[i], keys[i]));
        }

        return fresh;
    }
}
