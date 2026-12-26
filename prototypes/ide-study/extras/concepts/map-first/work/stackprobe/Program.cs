// Prints the laid-out stack of a character (private Character.Stack(), reached by reflection), and its choices.
using System.Reflection;
using MyRpg.Core;
using MyRpg.Rules;
var rules = Rulebook.Load(args[0]);
var c = CharacterFile.Load(args[1], rules);
var stack = (IReadOnlyList<Layer>)typeof(Character).GetMethod("Stack", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(c, null)!;
Console.WriteLine($"stack: {stack.Count} layers");
foreach (var l in stack) Console.WriteLine($"  {l.Source}");
Console.WriteLine("choices:");
foreach (var ch in c.Choices) Console.WriteLine($"  {ch}");
