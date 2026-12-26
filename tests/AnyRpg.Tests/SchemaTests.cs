using System.Globalization;
using System.Reflection;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AnyRpg.Core;
using AnyRpg.Rules;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace AnyRpg.Tests;

/// <summary>
/// The JSON Schemas in the schemas folder, which let an editor mark a wrong key as it is typed.
/// They say again what the engine reads, so they are held against it: every file the repository ships fits them,
/// a file with a mistake of shape does not, and their keywords are the engine's.
/// </summary>
public class SchemaTests
{
    private static readonly JsonNode RuleFile = Schema("rule-file.schema.json");
    private static readonly JsonNode CharacterFile = Schema("character-file.schema.json");
    private static readonly JsonNode TableFile = Schema("table-file.schema.json");

    [Test]
    public void EveryRuleFileOfTheRepositoryFitsItsSchema() =>
        Files("rules", "Rulebook").Concat(OfTables("rules")).SelectMany(file => ProblemsOf(file, RuleFile)).Should().BeEmpty();

    [Test]
    public void EveryCharacterFileOfTheRepositoryFitsItsSchema() =>
        Files("characters").Concat(OfTables("party")).SelectMany(file => ProblemsOf(file, CharacterFile)).Should().BeEmpty();

    [Test]
    public void EveryTableFileOfTheRepositoryFitsItsSchema()
    {
        var files = OfTables("table.yml").ToList();

        files.Should().NotBeEmpty("the repository has a sample table");
        files.SelectMany(file => ProblemsOf(file, TableFile)).Should().BeEmpty();
    }

    [TestCase("book: ../../rules/dnd5e")]
    [TestCase("# The table of Friday.\nbook: dnd5e")]
    public void TableFileThatTheEngineReadsFitsTheSchema(string yaml) =>
        Documents(yaml).SelectMany(document => Problems(document, TableFile, "")).Should().BeEmpty();

    [TestCase("bok: ../../rules/dnd5e", TestName = "a key that is no keyword of a table file")]
    [TestCase("book:", TestName = "a book with nothing after it")]
    [TestCase("book: [../a, ../b]", TestName = "two books")]
    [TestCase("book: ../a\nrules: mine", TestName = "a word a table file does not have")]
    [TestCase("name: Helmet", TestName = "a rule file in the place of a table file")]
    public void TableFileWithAMistakeOfShapeDoesNotFitTheSchema(string yaml) =>
        Documents(yaml).SelectMany(document => Problems(document, TableFile, "")).Should().NotBeEmpty();

    // The forms the rulebooks of the repository may not use, so the schema is not only held against what they happen to write.
    [TestCase("name: Knight\nrequires: [Squire, { one_of: [Iron Oath, Silver Oath] }]")]
    [TestCase("name: Guild Pass\nrequires: { one_of: Carters }")]
    [TestCase("name: Charm\nstacks: true\nfeatures:\n  Luck: { text: You reroll a 1., if: Level > 2, once: true }")]
    [TestCase("name: Manual\nsheet:\n  Strength: { add: 2, up_to: 20 }\n  Speed: { times: 0.5, round: down }\n  Grit: { at_least: 1 }\n  Load: { at_most: 9, if: Grit > 0 }")]
    [TestCase("name: Squire\nchoose:\n  Training:\n    - pick: 2\n      from: Calling\n    - pick: Level\n      from: [Knight, Page]")]
    [TestCase("name: Priest\nadds_to:\n  Prayer Book: []\nbrings: Robe\ngroups: Calling")]
    [TestCase("name: Monk\ncounts: [Level, MonkLevel]\nlevels:\n  1:\n    sheet:\n      Ki: 0\n  +2:\n  03:\n    with: 1")]
    [TestCase("name: Rank\nfollows: Renown\nlevels:\n  5:\n    sheet:\n      Pay: 2\n    features:\n      Salute: They salute you.")]
    [TestCase("name: 1984\nabout:\n  Pages: 328\n  Banned: true")]
    public void RuleFileThatTheEngineReadsFitsTheSchema(string yaml)
    {
        // The engine reads names only once every file is read, so these are held against the schema alone.
        // 03 holds a key no level has: the one case here that must not fit, so the test is not blind.
        var problems = Documents(yaml).SelectMany(document => Problems(document, RuleFile, "")).ToList();

        if (yaml.Contains("with: 1"))
            problems.Should().ContainSingle().Which.Should().Contain("with");
        else
            problems.Should().BeEmpty();
    }

    [TestCase("nam: Helmet", TestName = "a key that is no keyword")]
    [TestCase("sheet:\n  Armor: 1", TestName = "a layer with no name")]
    [TestCase("name:", TestName = "a name with nothing after it")]
    [TestCase("name: Helmet\nsheet:\n  Armor: { ad: 1 }", TestName = "a typo in an operation")]
    [TestCase("name: Helmet\n---\nname: Visor\nsheet:\n  Armor: { ad: 1 }", TestName = "a typo in the second layer of a file")]
    [TestCase("name: Thief\nsheet:\n  Sleight of Hand: 1", TestName = "a value of several words")]
    [TestCase("name: Helmet\nsheet:\n  Armor: { add: 1, at_least: 2 }", TestName = "two operations in a line")]
    [TestCase("name: Helmet\nsheet:\n  Armor: { if: Level > 1 }", TestName = "a line with no operation")]
    [TestCase("name: Helmet\nsheet:\n  Armor: { at_least: 1, up_to: 3 }", TestName = "up_to without add")]
    [TestCase("name: Helmet\nsheet:\n  Armor: { add: 1, round: up }", TestName = "round without times")]
    [TestCase("name: Helmet\nsheet:\n  Armor: { times: 2, round: sideways }", TestName = "round that is not up or down")]
    [TestCase("name: Helmet\nstacks: often", TestName = "stacks that is not true or false")]
    [TestCase("name: Helmet\nfeatures:\n  Visor: { if: Level > 1 }", TestName = "a feature with no text")]
    [TestCase("name: Helmet\nrequires: { any_of: [Squire] }", TestName = "a typo in one_of")]
    [TestCase("name: Helmet\nrequires: { one_of: [] }", TestName = "one of an empty list")]
    [TestCase("name: Squire\nchoose:\n  Training: { pick: 0, from: Calling }", TestName = "a pick of none")]
    [TestCase("name: Squire\nchoose:\n  Training: { pick: 1, from: [] }", TestName = "a choice from an empty list")]
    [TestCase("name: Squire\nchoose:\n  Training: { pick: 1 }", TestName = "a choice with no from")]
    [TestCase("name: Squire\nchoose:\n  Training: []", TestName = "a choice with no way to answer it")]
    [TestCase("name: Monk\nlevels:\n  1:\nsheet:\n  Ki: 0", TestName = "a sheet next to levels")]
    [TestCase("name: Monk\nlevels:\n  first:\n    sheet:\n      Ki: 0", TestName = "a level that is no number")]
    [TestCase("name: Monk\ncounts: Level", TestName = "counts with no levels")]
    [TestCase("name: Rank\nfollows: Renown", TestName = "follows with no levels")]
    [TestCase("name: Rank\nfollows: Renown\ncounts: Level\nlevels:\n  1:", TestName = "follows next to counts")]
    [TestCase("name: Rank\nfollows: Renown\nlevels:\n  1:\n    choose:\n      Post: { pick: 1, from: Post }", TestName = "a choice in a level that follows a value")]
    [TestCase("name: Helmet\nwith:\n  Squire:\n    stacks: true", TestName = "a part that says more than a part can")]
    [TestCase("base: Base\nlayers: [Helmet]", TestName = "a character file among the rules")]
    public void RuleFileWithAMistakeOfShapeDoesNotFitTheSchema(string yaml) =>
        Documents(yaml).SelectMany(document => Problems(document, RuleFile, "")).Should().NotBeEmpty();

    [TestCase("base: Base\nlayers: Shield\npicks:\n  Boon:\n    - Gift: Mighty\n    - {}\n  Base:\n    Callings: [Scout, Smith]")]
    public void CharacterFileThatTheEngineReadsFitsTheSchema(string yaml) =>
        Documents(yaml).SelectMany(document => Problems(document, CharacterFile, "")).Should().BeEmpty();

    [TestCase("layers: [Shield]", TestName = "a character with no base")]
    [TestCase("base: Base\nlayer: [Shield]", TestName = "a key that is no keyword of a character file")]
    [TestCase("base: Base\nvalues:\n  Strength: strong", TestName = "a value that is no number")]
    [TestCase("base: Base\npicks: [Scout]", TestName = "picks that name no layer that asks")]
    [TestCase("base: Base\npicks:\n  Base: Scout", TestName = "picks that name no choice")]
    [TestCase("name: Helmet", TestName = "a rule file among the characters")]
    public void CharacterFileWithAMistakeOfShapeDoesNotFitTheSchema(string yaml) =>
        Documents(yaml).SelectMany(document => Problems(document, CharacterFile, "")).Should().NotBeEmpty();

    // A keyword the engine gains and the schema lacks would be marked as a mistake in every file that uses it.
    [Test]
    public void SchemasKnowTheKeywordsOfTheEngineAndNoOther()
    {
        var keywords = typeof(Rulebook).Assembly.GetType("AnyRpg.Rules.Keywords")!;
        // Every constant of Keywords is a key of a rule file, but unlimited, the word of a formula.
        var ofRules = keywords.GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral && field.Name != "Unlimited")
            .Select(field => (string)field.GetRawConstantValue()!);
        var line = (string[])keywords.GetField("Line")!.GetValue(null)!;
        var roundings = (IReadOnlyDictionary<string, Rounding>)keywords.GetField("Roundings")!.GetValue(null)!;
        var ofCharacters = (string[])typeof(Rules.CharacterFile)
            .GetField("Words", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;

        Keys(RuleFile).Should().BeEquivalentTo(ofRules);
        Keys(RuleFile["definitions"]!["change"]!).Should().BeEquivalentTo(line);
        RuleFile["definitions"]!["change"]!["properties"]!["round"]!["enum"]!.AsArray()
            .Select(way => way!.GetValue<string>()).Should().BeEquivalentTo(roundings.Keys);
        Keys(CharacterFile).Should().BeEquivalentTo(ofCharacters);
        Keys(TableFile).Should().BeEquivalentTo(
            [(string)typeof(Rulebook).Assembly.GetType("AnyRpg.Rules.TableFile")!.GetField("Book")!.GetRawConstantValue()!]);
    }

    // Every name under a "properties" of the schema, however deep.
    private static IEnumerable<string> Keys(JsonNode? schema) => schema switch
    {
        JsonObject parts => parts
            .SelectMany(part => part.Key == "properties"
                ? part.Value!.AsObject().Select(key => key.Key).Concat(Keys(part.Value))
                : Keys(part.Value))
            .Distinct(),
        JsonArray parts => parts.SelectMany(Keys).Distinct(),
        _ => [],
    };

    private static JsonNode Schema(string file) =>
        JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "schemas", file)))!;

    // The YAML files copied next to the tests, by folder.
    private static IEnumerable<string> Files(params string[] folders) =>
        folders.SelectMany(folder => Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, folder), "*.yml", SearchOption.AllDirectories));

    // The YAML files of the tables copied next to the tests that are at this place in the folder of their table:
    // its file, table.yml, or all under its folder of rules or of characters.
    private static IEnumerable<string> OfTables(string place) =>
        Files("tables").Where(file => Path.GetRelativePath(Path.Combine(AppContext.BaseDirectory, "tables"), file)
            .Split(Path.DirectorySeparatorChar).ElementAtOrDefault(1) == place);

    private static IEnumerable<string> ProblemsOf(string file, JsonNode schema) =>
        Documents(File.ReadAllText(file))
            .SelectMany(document => Problems(document, schema, ""))
            .Select(problem => $"{Path.GetRelativePath(AppContext.BaseDirectory, file)}{problem}");

    // Each document of a YAML text as JSON, the way an editor's YAML support reads it before it looks at a schema.
    private static List<JsonNode?> Documents(string yaml)
    {
        var stream = new YamlStream();
        stream.Load(new StringReader(yaml));
        return stream.Documents.Select(document => Json(document.RootNode)).ToList();
    }

    private static JsonNode? Json(YamlNode node) => node switch
    {
        YamlMappingNode lines => new JsonObject(lines.Children.Select(line =>
            KeyValuePair.Create(((YamlScalarNode)line.Key).Value!, Json(line.Value)))),
        YamlSequenceNode items => new JsonArray([.. items.Children.Select(Json)]),
        // A tag like !!str says what a text is, whatever it looks like. No file has one, and one stops the test.
        YamlScalarNode { Tag.IsEmpty: false } tagged => throw new NotSupportedException($"The test reads no tag of YAML: {tagged.Tag}."),
        YamlScalarNode { Style: ScalarStyle.Plain, Value: var text } => Plain(text!),
        YamlScalarNode text => JsonValue.Create(text.Value),
        _ => throw new NotSupportedException($"The test reads no {node.NodeType} of YAML."),
    };

    // What a text with no quotes is in YAML 1.2: nothing, true or false, a number, or a text.
    // ponytail: .inf, .nan, 0x and 0o numbers are read as texts. Both are a text to the schemas, so it changes nothing.
    private static JsonNode? Plain(string text) => text switch
    {
        "" or "~" or "null" or "Null" or "NULL" => null,
        "true" or "True" or "TRUE" => JsonValue.Create(true),
        "false" or "False" or "FALSE" => JsonValue.Create(false),
        _ when Regex.IsMatch(text, @"^[-+]?(\.[0-9]+|[0-9]+(\.[0-9]*)?)([eE][-+]?[0-9]+)?$") =>
            JsonValue.Create(double.Parse(text, CultureInfo.InvariantCulture)),
        _ => JsonValue.Create(text),
    };

    // What says nothing about whether a value fits.
    private static readonly string[] Notes = ["$schema", "title", "markdownDescription", "errorMessage", "definitions"];

    /// <summary>
    /// What is wrong with a value held against a schema, each problem with where it is.
    /// ponytail: this reads the part of JSON Schema draft-07 the two schemas use, and a keyword outside it
    /// stops the test, so a schema cannot lean on what nothing here checks. Take a library that reads all of it
    /// if the schemas ever need more.
    /// </summary>
    private static List<string> Problems(JsonNode? value, JsonNode schema, string at)
    {
        // A schema that is only true or false: everything fits it, or nothing does.
        if (schema is JsonValue fits)
            return fits.GetValue<bool>() ? [] : [$"{at}: is not allowed here"];

        var rules = schema.AsObject();
        var root = schema.Root;

        // In draft-07 a $ref stands for the schema it names, and only notes go next to it.
        if (rules["$ref"] is { } named)
        {
            var beside = rules.Select(rule => rule.Key).Except(["$ref", .. Notes]).ToList();
            if (beside.Count > 0)
                throw new NotSupportedException($"Next to a $ref, draft-07 reads no {string.Join(", ", beside)}.");

            return Problems(value, root["definitions"]![named.GetValue<string>().Split('/')[^1]]!, at);
        }

        var problems = new List<string>();
        var lines = value as JsonObject;
        var items = value as JsonArray;
        var text = value is JsonValue && value.GetValueKind() == System.Text.Json.JsonValueKind.String ? value.GetValue<string>() : null;
        double? number = value is JsonValue && value.GetValueKind() == System.Text.Json.JsonValueKind.Number ? value.GetValue<double>() : null;

        foreach (var (keyword, rule) in rules)
        {
            switch (keyword)
            {
                case "type":
                    var types = rule is JsonArray several ? several.Select(type => type!.GetValue<string>()).ToList() : [rule!.GetValue<string>()];
                    if (!types.Any(type => Is(value, type)))
                        problems.Add($"{at}: expected {string.Join(" or ", types)}");
                    break;
                case "enum":
                    if (!rule!.AsArray().Any(allowed => JsonNode.DeepEquals(allowed, value)))
                        problems.Add($"{at}: is none of {rule.ToJsonString()}");
                    break;
                case "pattern":
                    if (text != null && !Regex.IsMatch(text, rule!.GetValue<string>()))
                        problems.Add($"{at}: does not match {rule}");
                    break;
                case "minimum":
                    if (number < rule!.GetValue<double>())
                        problems.Add($"{at}: is less than {rule}");
                    break;
                case "minItems":
                    if (items?.Count < rule!.GetValue<int>())
                        problems.Add($"{at}: has fewer than {rule} items");
                    break;
                case "items":
                    if (items != null)
                        problems.AddRange(items.SelectMany((item, index) => Problems(item, rule!, $"{at}[{index}]")));
                    break;
                case "required":
                    if (lines != null)
                        problems.AddRange(rule!.AsArray().Select(key => key!.GetValue<string>())
                            .Where(key => !lines.ContainsKey(key)).Select(key => $"{at}: '{key}' is missing"));
                    break;
                case "dependencies":
                    if (lines != null)
                        problems.AddRange(rule!.AsObject().Where(key => lines.ContainsKey(key.Key))
                            .SelectMany(key => Problems(value, key.Value!, $"{at} (with '{key.Key}')")));
                    break;
                case "properties":
                    if (lines != null)
                        problems.AddRange(rule!.AsObject().Where(key => lines.ContainsKey(key.Key))
                            .SelectMany(key => Problems(lines[key.Key], key.Value!, $"{at}/{key.Key}")));
                    break;
                case "additionalProperties":
                    var others = lines?.Where(line => rules["properties"]?.AsObject().ContainsKey(line.Key) != true) ?? [];
                    problems.AddRange(rule is JsonObject
                        ? others.SelectMany(line => Problems(line.Value, rule, $"{at}/{line.Key}"))
                        : rule!.GetValue<bool>() ? [] : others.Select(line => $"{at}: unknown key '{line.Key}'"));
                    break;
                case "propertyNames":
                    if (lines != null)
                        problems.AddRange(lines.SelectMany(line => Problems(JsonValue.Create(line.Key), rule!, $"{at}/{line.Key} (the name)")));
                    break;
                case "allOf":
                    problems.AddRange(rule!.AsArray().SelectMany(part => Problems(value, part!, at)));
                    break;
                case "if":
                    if (Problems(value, rule!, at).Count == 0)
                        problems.AddRange(Problems(value, rules["then"]!, at));
                    break;
                case "then":
                    break;
                default:
                    if (!Notes.Contains(keyword))
                        throw new NotSupportedException($"The test reads no '{keyword}' of JSON Schema.");
                    break;
            }
        }

        return problems;
    }

    private static bool Is(JsonNode? value, string type) => type switch
    {
        "null" => value is null,
        "object" => value is JsonObject,
        "array" => value is JsonArray,
        "string" => value?.GetValueKind() == System.Text.Json.JsonValueKind.String,
        "boolean" => value?.GetValueKind() is System.Text.Json.JsonValueKind.True or System.Text.Json.JsonValueKind.False,
        "number" => value?.GetValueKind() == System.Text.Json.JsonValueKind.Number,
        "integer" => value?.GetValueKind() == System.Text.Json.JsonValueKind.Number && value.GetValue<double>() % 1 == 0,
        _ => throw new NotSupportedException($"The test reads no type '{type}' of JSON Schema."),
    };
}
