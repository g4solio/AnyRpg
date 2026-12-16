using YamlDotNet.RepresentationModel;
// Reads a rule file into the YAML model the engine uses and writes it back: what a form that saves this way would do.
var text = File.ReadAllText(args[0]);
var stream = new YamlStream();
stream.Load(new StringReader(text));
var written = new StringWriter();
stream.Save(written, assignAnchors: false);
var after = written.ToString();
int Comments(string s) => s.Split('\n').Count(line => line.TrimStart().StartsWith('#'));
Console.WriteLine($"comment lines before {Comments(text)}, after {Comments(after)}; lines before {text.Split('\n').Length}, after {after.Split('\n').Length}");
Console.WriteLine(string.Join("\n", after.Split('\n').Take(12)));
