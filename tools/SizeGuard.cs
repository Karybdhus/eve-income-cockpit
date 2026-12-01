#:package Microsoft.CodeAnalysis.CSharp

// Size guard: fails when a method exceeds 80 or a file exceeds 400 non-empty lines.
// Run: dotnet run tools/SizeGuard.cs -- <root>
// The limits are a safety net, not a replacement for single responsibility.

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

const int MaxMethodLines = 80;
const int MaxFileLines = 400;

var root = args.Length > 0 ? args[0] : Directory.GetCurrentDirectory();
var violations = SourceFiles(root).SelectMany(CheckFile).ToList();

foreach (var violation in violations)
{
    Console.Error.WriteLine(violation);
}

Console.WriteLine(violations.Count == 0 ? "Size guard: ok" : $"Size guard: {violations.Count} violation(s)");
return violations.Count == 0 ? 0 : 1;

static IEnumerable<string> SourceFiles(string root)
{
    return Directory
        .EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
        .Where(path => !IsGenerated(path));
}

static bool IsGenerated(string path)
{
    var separator = Path.DirectorySeparatorChar;

    return path.Contains($"{separator}obj{separator}", StringComparison.Ordinal)
        || path.Contains($"{separator}bin{separator}", StringComparison.Ordinal);
}

static IEnumerable<string> CheckFile(string path)
{
    var text = File.ReadAllText(path);
    var fileLines = CountNonEmptyLines(text);

    if (fileLines > MaxFileLines)
    {
        yield return $"{path}: file has {fileLines} non-empty lines (max {MaxFileLines})";
    }

    foreach (var method in Methods(text))
    {
        var methodLines = CountNonEmptyLines(method.Node.ToFullString());

        if (methodLines > MaxMethodLines)
        {
            yield return $"{path}:{method.Line}: {method.Name} has {methodLines} non-empty lines (max {MaxMethodLines})";
        }
    }
}

static IEnumerable<(string Name, int Line, SyntaxNode Node)> Methods(string text)
{
    var tree = CSharpSyntaxTree.ParseText(text);

    return tree
        .GetRoot()
        .DescendantNodes()
        .OfType<BaseMethodDeclarationSyntax>()
        .Select(node => (Name(node), node.GetLocation().GetLineSpan().StartLinePosition.Line + 1, (SyntaxNode)node));
}

static string Name(BaseMethodDeclarationSyntax node)
{
    return node switch
    {
        MethodDeclarationSyntax method => method.Identifier.Text,
        ConstructorDeclarationSyntax constructor => constructor.Identifier.Text,
        _ => node.Kind().ToString(),
    };
}

static int CountNonEmptyLines(string text)
{
    return text.Split('\n').Count(line => !string.IsNullOrWhiteSpace(line));
}
