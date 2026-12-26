namespace AnyRpg.Rules;

/// <summary>
/// The file that makes a folder the folder of a table: <c>table.yml</c>, with the book the table plays.
/// <code>
/// book: ../../rules/dnd5e
/// </code>
/// The book is a rulebook folder, written as its path from the folder of the table.
/// </summary>
internal sealed class TableFile : YamlFile
{
    // The one word of a table file.
    public const string Book = "book";

    public TableFile(string yaml, string file) : base(file)
    {
        var documents = Documents(yaml).ToList();
        if (documents.Count != 1)
            throw new RuleFileException(FileName, 1, "expected one table: a line 'book:' with the folder of the rulebook the table plays.");

        var book = Required(Mapping(documents[0], Book), Book);

        Named = Text(book);
        Line = book.Start.Line;
    }

    /// <summary>The book as the file writes it.</summary>
    public string Named { get; }

    /// <summary>The line the book is written at, for a mistake about it.</summary>
    public long Line { get; }
}
