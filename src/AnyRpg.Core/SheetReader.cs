namespace AnyRpg.Core;

/// <summary>
/// What a rule gets to look at: the sheet, read-only.
/// It remembers which values were read, so the sheet can later explain where a number comes from.
/// </summary>
public class SheetReader
{
    private readonly Sheet _sheet;
    private readonly HashSet<string> _reads = new();

    internal SheetReader(Sheet sheet)
    {
        _sheet = sheet;
    }

    public IReadOnlyCollection<string> Reads => _reads;

    /// <summary>
    /// A problem for each value read that nothing defines, naming the layer and what of it read the value,
    /// a rule, a check or a choice: "Base (Pace: add 2 + Grti) reads 'Grti', which nothing defines."
    /// </summary>
    internal IEnumerable<string> UndefinedReads(string source, object what) =>
        _reads.Where(value => !_sheet.Defines(value))
            .Select(value => $"{source} ({what}) reads '{value}', which nothing defines.");

    /// <summary>A value nothing has defined yet reads as zero.</summary>
    public double this[string value]
    {
        get
        {
            _reads.Add(value);
            return _sheet.ValueOrZero(value);
        }
    }

    /// <summary>
    /// Whether some layer gives the value. Asking counts as a read of a value that is there,
    /// and asking about one that is not is no mistake.
    /// </summary>
    public bool Has(string value)
    {
        if (_sheet.Defines(value))
            _reads.Add(value);

        return _sheet.Defines(value);
    }
}
