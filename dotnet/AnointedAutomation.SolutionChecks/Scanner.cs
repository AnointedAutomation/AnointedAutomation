// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Microsoft.Build.Graph;
using Microsoft.Build.Execution;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Security.Cryptography;
using System.Text;

namespace AnointedAutomation.SolutionChecks;

internal sealed class Scanner
{
    private readonly Dictionary<string, List<Candidate>> candidates = new(StringComparer.Ordinal);
    private readonly HashSet<string> files = new(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
    private readonly Dictionary<string, List<Site>> groups = new(StringComparer.Ordinal);

    internal static int Run(string solution, string configuration, string[] baseline)
    {
        ProjectGraph graph = new(solution, new Dictionary<string, string> { ["Configuration"] = configuration });
        Scanner scanner = new();
        string root = Path.GetDirectoryName(solution) ?? throw new InvalidOperationException(solution);
        int count = 0;
        foreach (ProjectInstance project in graph.ProjectNodes.Select(node => node.ProjectInstance).OrderBy(n => n.FullPath, StringComparer.Ordinal))
        {
            if (!project.FullPath.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase)) continue;
            scanner.ReadProject(project, root);
            count++;
        }
        if (scanner.files.Count == 0) throw new InvalidOperationException("No C# compile inputs found.");
        Console.Error.WriteLine($"AA solution checks: {count} project evaluations, {scanner.files.Count} source files.");
        scanner.CompareCandidates();
        return scanner.Report(root, baseline.CountBy(line => line, StringComparer.Ordinal).ToDictionary(StringComparer.Ordinal));
    }

    private void Add(MemberDeclarationSyntax member, SyntaxToken identifier, string project, Lazy<SemanticModel> model)
    {
        SyntaxToken[] tokens = member.DescendantTokens().ToArray();
        if (tokens.Length < 60 && member.Kind() != SyntaxKind.EnumDeclaration && member.Kind() != SyntaxKind.FieldDeclaration) return;
        if (member.Kind() == SyntaxKind.MethodDeclaration)
        {
            // Discard unique shapes before asking Roslyn to bind any names.
            string shape = Fingerprint(tokens, null, identifier);
            if (!candidates.TryGetValue(shape, out List<Candidate>? matches))
            {
                matches = [];
                candidates.Add(shape, matches);
            }
            matches.Add(new Candidate(project, identifier, member, model));
            return;
        }
        AddSite(Fingerprint(tokens, null, default), project, identifier);
    }

    private void AddSite(string hash, string project, SyntaxToken identifier)
    {
        if (!groups.TryGetValue(hash, out List<Site>? sites))
        {
            sites = [];
            groups.Add(hash, sites);
        }
        FileLinePositionSpan span = identifier.GetLocation().GetLineSpan();
        Site site = new(project, span.Path, span.StartLinePosition.Line + 1, identifier.Text);
        if (!sites.Contains(site)) sites.Add(site);
    }

    private void CompareCandidates()
    {
        foreach (List<Candidate> matches in candidates.Values)
        {
            if (matches.All(m => string.Equals(m.Project, matches[0].Project, StringComparison.Ordinal))) continue;
            foreach (Candidate match in matches)
            {
                string hash = Fingerprint(match.Method.DescendantTokens(), match.Model.Value, match.Identifier);
                AddSite(hash, match.Project, match.Identifier);
            }
        }
    }

    private static string Fingerprint(IEnumerable<SyntaxToken> tokens, SemanticModel? model, SyntaxToken identifier)
    {
        Dictionary<ISymbol, int> names = new(SymbolEqualityComparer.Default);
        StringBuilder text = new();

        foreach (SyntaxToken token in tokens)
        {
            string value = token.Text;
            if (identifier != default && token.IsKind(SyntaxKind.IdentifierToken))
                value = model == null ? "#" : Normalize(token, identifier, model, names);
            text.Append(value.Length).Append(':').Append(value);
        }
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString())));
    }

    private static SyntaxToken GetIdentifier(MemberDeclarationSyntax member)
    {
        return member switch
        {
            MethodDeclarationSyntax m when m.Body != null || m.ExpressionBody != null => m.Identifier,
            ClassDeclarationSyntax c => c.Identifier,
            EnumDeclarationSyntax e => e.Identifier,
            FieldDeclarationSyntax field when field.Modifiers.Any(SyntaxKind.ConstKeyword) => field.Declaration.Variables.First().Identifier,
            _ => default
        };
    }

    private static string Normalize(SyntaxToken token, SyntaxToken identifier, SemanticModel model, Dictionary<ISymbol, int> names)
    {
        if (token == identifier) return "#method";
        if (!token.IsKind(SyntaxKind.IdentifierToken) || token.Parent == null) return token.Text;
        ISymbol? symbol = token.Parent switch
        {
            IdentifierNameSyntax => model.GetSymbolInfo(token.Parent).Symbol,
            ParameterSyntax or VariableDeclaratorSyntax or ForEachStatementSyntax or SingleVariableDesignationSyntax or CatchDeclarationSyntax
                => model.GetDeclaredSymbol(token.Parent),
            _ => null
        };
        if (symbol == null || (symbol.Kind != SymbolKind.Local && symbol.Kind != SymbolKind.Parameter)) return token.Text;
        names.TryAdd(symbol, names.Count);
        return "#" + names[symbol];
    }

    private void ReadProject(ProjectInstance project, string root)
    {
        string name = Path.GetRelativePath(root, project.FullPath).Replace('\\', '/');
        CSharpParseOptions options = new(preprocessorSymbols: project.GetPropertyValue("DefineConstants")
            .Split([';', ',', ' '], StringSplitOptions.RemoveEmptyEntries));
        foreach (ProjectItemInstance item in project.GetItems("Compile"))
        {
            string path = item.GetMetadataValue("FullPath");
            if (path.EndsWith(".g.cs", StringComparison.OrdinalIgnoreCase)
                || path.EndsWith(".generated.cs", StringComparison.OrdinalIgnoreCase)
                || path.EndsWith(".designer.cs", StringComparison.OrdinalIgnoreCase)) continue;
            files.Add(path);
            string source = File.ReadAllText(path);
            SyntaxTree tree = CSharpSyntaxTree.ParseText(source, options, path);
            SyntaxNode unit = tree.GetRoot();
            if (unit.GetLeadingTrivia().ToFullString().Contains("<auto-generated", StringComparison.OrdinalIgnoreCase)) continue;
            Lazy<SemanticModel> model = new(() => CSharpCompilation.Create("Analysis", [tree]).GetSemanticModel(tree));
            foreach (MemberDeclarationSyntax member in unit.DescendantNodes().OfType<MemberDeclarationSyntax>())
            {
                SyntaxToken identifier = GetIdentifier(member);
                if (identifier != default) Add(member, identifier, name, model);
            }
        }
    }

    private int Report(string root, Dictionary<string, int> baseline)
    {
        int failures = 0;
        foreach ((string hash, List<Site> sites) in groups.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            if (sites.Count < 2) continue;
            Site[] sorted = sites.OrderBy(s => s.Project, StringComparer.Ordinal)
                .ThenBy(s => s.File, StringComparer.Ordinal).ThenBy(s => s.Line).ToArray();
            foreach (Site site in sorted)
            {
                Site? other = sorted.FirstOrDefault(s => !string.Equals(s.Project, site.Project, StringComparison.Ordinal)
                    && !files.Comparer.Equals(s.File, site.File));
                if (other == null) continue;
                string key = $"{hash} {site.Project} {Path.GetRelativePath(root, site.File).Replace('\\', '/')} {site.Member}";
                if (baseline.TryGetValue(key, out int remaining) && remaining > 0)
                {
                    baseline[key]--;
                    continue;
                }
                Console.Error.WriteLine($"{site.File}({site.Line}): error AA0020: {site.Member} duplicates {other.Member} at {other.File}({other.Line}) [{site.Project}]");
                Console.WriteLine(key);
                failures++;
            }
        }
        return failures == 0 ? 0 : 1;
    }

    private sealed record Candidate(string Project, SyntaxToken Identifier, MemberDeclarationSyntax Method, Lazy<SemanticModel> Model);

    private sealed record Site(string Project, string File, int Line, string Member);
}
