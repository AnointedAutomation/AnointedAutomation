// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Analyzers;
using AnointedAutomation.Logging;
using Microsoft.Build.Locator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.MSBuild;

namespace AnointedAutomation.DocFill.Cli
{
    /// <summary>
    /// Finds the members of a solution or project that need documentation, by asking
    /// <see cref="DocCommentInspector"/> about each declaration.
    /// </summary>
    public sealed class DocScanner
    {
        /// <summary>Guards the one MSBuild registration of the process.</summary>
        private static readonly object LocatorLock = new object();
        /// <summary>The characters that separate path segments on any platform.</summary>
        private static readonly char[] PathSeparators = { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar };
        /// <summary>How long the load, and then each project, may take.</summary>
        private readonly TimeSpan stepTimeout;

        /// <summary>
        /// Initializes a new instance of the <see cref="DocScanner"/> class that gives the load and each project five
        /// minutes.
        /// </summary>
        public DocScanner()
            : this(TimeSpan.FromMinutes(5))
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="DocScanner"/> class with a chosen timeout.
        /// </summary>
        /// <param name="stepTimeout">How long the load, and then each project, may take.</param>
        internal DocScanner(TimeSpan stepTimeout)
        {
            this.stepTimeout = stepTimeout;
        }

        /// <summary>
        /// Scans a solution or a project. Generated files and files under obj/ and bin/ are skipped.
        /// </summary>
        /// <param name="solutionOrProjectPath">The .sln or .csproj to scan.</param>
        /// <param name="ct">The token that stops the scan.</param>
        /// <returns>The files that have work, ordered by path.</returns>
        /// <exception cref="DocScanException">The path is not usable, a project did not load, or a step timed out.</exception>
        /// <remarks>A file MSBuild cannot read at all surfaces as the exception MSBuild throws.</remarks>
        /// <exception cref="OperationCanceledException"><paramref name="ct"/> was cancelled.</exception>
        public async Task<IReadOnlyList<DocFileWork>> Scan(string solutionOrProjectPath, CancellationToken ct)
        {
            DocScanResult result = await ScanAll(solutionOrProjectPath, ct).ConfigureAwait(false);
            return result.Files;
        }

        /// <summary>
        /// Decides whether a file is under the obj or bin folder of its project.
        /// </summary>
        /// <param name="projectDirectory">The folder of the project file.</param>
        /// <param name="filePath">The source file.</param>
        /// <returns>True for build output.</returns>
        internal static bool IsBuildOutput(string projectDirectory, string filePath)
        {
            string[] segments = Path.GetRelativePath(projectDirectory, filePath)
                .Split(PathSeparators);
            return segments.Take(segments.Length - 1).Any(segment =>
                string.Equals(segment, "obj", StringComparison.OrdinalIgnoreCase)
                || string.Equals(segment, "bin", StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Scans like <see cref="Scan"/>, and also names the files that have findings on existing doc comments.
        /// </summary>
        /// <param name="solutionOrProjectPath">The .sln or .csproj to scan.</param>
        /// <param name="ct">The token that stops the scan.</param>
        /// <returns>The work and the files with findings.</returns>
        internal async Task<DocScanResult> ScanAll(string solutionOrProjectPath, CancellationToken ct)
        {
            ArgumentNullException.ThrowIfNull(solutionOrProjectPath);
            ct.ThrowIfCancellationRequested();
            string extension = Path.GetExtension(solutionOrProjectPath);
            bool isSolution = string.Equals(extension, ".sln", StringComparison.OrdinalIgnoreCase);
            if (!isSolution && !string.Equals(extension, ".csproj", StringComparison.OrdinalIgnoreCase))
            {
                throw new DocScanException("'" + solutionOrProjectPath + "' is not a .sln or .csproj file.");
            }

            string fullPath = Path.GetFullPath(solutionOrProjectPath);
            if (!File.Exists(fullPath))
            {
                throw new DocScanException("'" + fullPath + "' does not exist.");
            }

            RegisterLocator();
            using (MSBuildWorkspace workspace = MSBuildWorkspace.Create())
            {
                ConcurrentQueue<string> failures = new ConcurrentQueue<string>();
                workspace.RegisterWorkspaceFailedHandler(args =>
                {
                    LogMessage.Warning("anointed-docfill: " + args.Diagnostic.Message);
                    if (args.Diagnostic.Kind == WorkspaceDiagnosticKind.Failure)
                    {
                        failures.Enqueue(args.Diagnostic.Message);
                    }
                });

                Solution solution = await WithTimeout(
                    token => OpenAsync(workspace, fullPath, isSolution, token),
                    fullPath,
                    ct).ConfigureAwait(false);

                // A project that did not load would make the scan report less work than there is.
                ThrowIfIncomplete(fullPath, failures);

                ScanState state = new ScanState();
                foreach (Project project in solution.Projects.Where(
                    project => string.Equals(project.Language, LanguageNames.CSharp, StringComparison.Ordinal)))
                {
                    await WithTimeout(
                        async token =>
                        {
                            await ScanProjectAsync(project, state, token).ConfigureAwait(false);
                            return true;
                        },
                        project.Name,
                        ct).ConfigureAwait(false);
                }

                return new DocScanResult(state.ToFiles(), state.FindingFiles);
            }
        }

        /// <summary>
        /// Refuses a load that reported failures.
        /// </summary>
        /// <param name="path">The solution or project that was opened.</param>
        /// <param name="failures">The load failures.</param>
        /// <exception cref="DocScanException">There is at least one failure.</exception>
        internal static void ThrowIfIncomplete(string path, IReadOnlyCollection<string> failures)
        {
            if (failures.Count > 0)
            {
                throw new DocScanException("'" + path + "' did not load completely: " + string.Join(" | ", failures));
            }
        }

        /// <summary>
        /// Lists the tags to write: the required tags that the inspector found missing or blank.
        /// </summary>
        /// <param name="declaration">The declaration.</param>
        /// <param name="symbol">The symbol it declares.</param>
        /// <param name="findings">What the inspector found.</param>
        /// <returns>The tag keys, empty when nothing has to be written.</returns>
        private static List<string> NeededTags(
            SyntaxNode declaration,
            ISymbol symbol,
            ImmutableArray<DocCommentFinding> findings)
        {
            ImmutableArray<string> required = DocCommentInspector.RequiredTags(declaration, symbol);
            if (findings.Any(finding => finding.kind == DocCommentFindingKind.Missing))
            {
                return required.ToList();
            }

            HashSet<string> wanted = new HashSet<string>(StringComparer.Ordinal);
            foreach (DocCommentFinding finding in findings)
            {
                string? key = TagKey(finding);
                if (key != null)
                {
                    wanted.Add(key);
                }
            }

            return required.Where(wanted.Contains).ToList();
        }

        /// <summary>
        /// Opens the solution or the single project.
        /// </summary>
        /// <param name="workspace">The workspace.</param>
        /// <param name="path">The full path.</param>
        /// <param name="isSolution">Whether the path is a solution.</param>
        /// <param name="ct">The token that stops the open.</param>
        /// <returns>The loaded solution.</returns>
        private static async Task<Solution> OpenAsync(MSBuildWorkspace workspace, string path, bool isSolution, CancellationToken ct)
        {
            if (isSolution)
            {
                return await workspace.OpenSolutionAsync(path, cancellationToken: ct).ConfigureAwait(false);
            }

            Project project = await workspace.OpenProjectAsync(path, cancellationToken: ct).ConfigureAwait(false);
            return project.Solution;
        }

        /// <summary>
        /// Registers the installed MSBuild once per process, before any MSBuild type loads.
        /// </summary>
        private static void RegisterLocator()
        {
            lock (LocatorLock)
            {
                if (!MSBuildLocator.IsRegistered)
                {
                    MSBuildLocator.RegisterDefaults();
                }
            }
        }

        /// <summary>
        /// Scans the hand-written files of one project.
        /// </summary>
        /// <param name="project">The project.</param>
        /// <param name="state">Where the members go.</param>
        /// <param name="ct">The token that stops the scan.</param>
        private static async Task ScanProjectAsync(Project project, ScanState state, CancellationToken ct)
        {
            Compilation? compilation = await project.GetCompilationAsync(ct).ConfigureAwait(false);
            if (compilation == null || project.FilePath == null)
            {
                throw new DocScanException("The project '" + project.Name + "' has no compilation.");
            }

            string? directory = Path.GetDirectoryName(project.FilePath);
            if (directory == null)
            {
                throw new DocScanException("The project '" + project.FilePath + "' has no folder.");
            }

            foreach (Document document in project.Documents)
            {
                if (document.FilePath == null || IsBuildOutput(directory, document.FilePath))
                {
                    continue;
                }

                SyntaxTree? tree = await document.GetSyntaxTreeAsync(ct).ConfigureAwait(false);
                if (tree == null)
                {
                    throw new DocScanException("'" + document.FilePath + "' could not be parsed.");
                }

                if (!GeneratedCode.IsGenerated(tree))
                {
                    await ScanTreeAsync(compilation, tree, state, ct).ConfigureAwait(false);
                }
            }
        }

        /// <summary>
        /// Records the documentable members of one file.
        /// </summary>
        /// <param name="compilation">The compilation that holds the tree.</param>
        /// <param name="tree">The file.</param>
        /// <param name="state">Where the members go.</param>
        /// <param name="ct">The token that stops the scan.</param>
        private static async Task ScanTreeAsync(Compilation compilation, SyntaxTree tree, ScanState state, CancellationToken ct)
        {
            SyntaxNode root = await tree.GetRootAsync(ct).ConfigureAwait(false);
            SemanticModel model = compilation.GetSemanticModel(tree);
            foreach (SyntaxNode declaration in root.DescendantNodes().Where(DocCommentInspector.IsDocumentable))
            {
                ct.ThrowIfCancellationRequested();

                // A field-like event declares its symbols through its variables, not through the declaration.
                EventFieldDeclarationSyntax? eventField = declaration as EventFieldDeclarationSyntax;
                SyntaxNode declarator = eventField == null ? declaration : eventField.Declaration.Variables[0];
                ISymbol? symbol = model.GetDeclaredSymbol(declarator, ct);
                int line = tree.GetLineSpan(declaration.Span, ct).StartLinePosition.Line + 1;
                string? docId = symbol == null ? null : symbol.GetDocumentationCommentId();
                if (symbol == null || docId == null)
                {
                    LogMessage.Warning("anointed-docfill: no symbol id for the declaration at " + tree.FilePath + ":" + line + "; skipped.");
                    continue;
                }

                ImmutableArray<DocCommentFinding> findings = DocCommentInspector.Inspect(declaration, symbol);
                bool missing = findings.Any(finding => finding.kind == DocCommentFindingKind.Missing);
                if (!missing)
                {
                    state.AddDocumented(compilation.AssemblyName, docId);
                }

                state.AddFindings(tree.FilePath, findings);

                List<string> needed = NeededTags(declaration, symbol, findings);
                if (needed.Count > 0)
                {
                    DocWorkItem item = new DocWorkItem(
                        tree.FilePath,
                        line,
                        docId,
                        symbol.Kind,
                        needed,
                        ContentHasher.Hash(declaration),
                        new DocDeclaration(declaration, symbol));
                    state.Add(compilation.AssemblyName, declaration.SpanStart, missing, item);
                }
            }
        }

        /// <summary>
        /// Names the tag a finding asks to have written.
        /// </summary>
        /// <param name="finding">The finding.</param>
        /// <returns>The tag key, or null for a stale, unexpected or orphan tag, which is not something to write.</returns>
        private static string? TagKey(DocCommentFinding finding)
        {
            switch (finding.kind)
            {
                case DocCommentFindingKind.BlankSummary:
                    return "summary";
                case DocCommentFindingKind.BlankReturns:
                case DocCommentFindingKind.MissingReturns:
                    return "returns";
                case DocCommentFindingKind.BlankParam:
                case DocCommentFindingKind.MissingParam:
                    return "param:" + finding.TagName;
                case DocCommentFindingKind.BlankTypeParam:
                case DocCommentFindingKind.MissingTypeParam:
                    return "typeparam:" + finding.TagName;
                default:
                    return null;
            }
        }

        /// <summary>
        /// Runs one step under the step timeout.
        /// </summary>
        /// <typeparam name="T">What the step returns.</typeparam>
        /// <param name="step">The step.</param>
        /// <param name="subject">The path or project the step works on.</param>
        /// <param name="ct">The token that stops the scan.</param>
        /// <returns>What the step returned.</returns>
        private async Task<T> WithTimeout<T>(Func<CancellationToken, Task<T>> step, string subject, CancellationToken ct)
        {
            // A source made with a zero timeout is cancelled at once; CancelAfter would wait for its timer.
            using (CancellationTokenSource deadline = new CancellationTokenSource(stepTimeout))
            using (CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(ct, deadline.Token))
            {
                try
                {
                    linked.Token.ThrowIfCancellationRequested();

                    // WaitAsync ends the wait even when the step ignores its token.
                    return await step(linked.Token).WaitAsync(linked.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException ex) when (!ct.IsCancellationRequested)
                {
                    LogMessage.Warning("anointed-docfill: '" + subject + "' timed out.", ex);
                    throw new DocScanException("'" + subject + "' timed out.", ex);
                }
            }
        }

        /// <summary>
        /// The members seen so far, across projects.
        /// </summary>
        private sealed class ScanState
        {
            /// <summary>The declarations that have tags to write.</summary>
            private readonly List<(string? Assembly, int Start, bool Missing, DocWorkItem Item)> candidates =
                new List<(string? Assembly, int Start, bool Missing, DocWorkItem Item)>();

            /// <summary>The members that have a doc comment on some declaration.</summary>
            private readonly HashSet<(string? Assembly, string DocId)> documented = new HashSet<(string? Assembly, string DocId)>();

            /// <summary>The files with a finding on an existing doc comment.</summary>
            private readonly HashSet<string> findingFiles = new HashSet<string>(StringComparer.Ordinal);

            /// <summary>
            /// Gets the files with a finding on an existing doc comment.
            /// </summary>
            public IReadOnlySet<string> FindingFiles => findingFiles;

            /// <summary>
            /// Records a member that has tags to write.
            /// </summary>
            /// <param name="assembly">The assembly that declares it.</param>
            /// <param name="start">Where the declaration starts in its file.</param>
            /// <param name="missing">Whether it has no doc comment at all.</param>
            /// <param name="item">The work item.</param>
            public void Add(string? assembly, int start, bool missing, DocWorkItem item)
            {
                candidates.Add((assembly, start, missing, item));
            }

            /// <summary>
            /// Records a member that has a doc comment on this declaration.
            /// </summary>
            /// <param name="assembly">The assembly that declares it.</param>
            /// <param name="docId">The documentation comment id.</param>
            public void AddDocumented(string? assembly, string docId)
            {
                documented.Add((assembly, docId));
            }

            /// <summary>
            /// Records the file when a finding is about a doc comment that exists.
            /// </summary>
            /// <param name="filePath">The file.</param>
            /// <param name="findings">The findings of one declaration.</param>
            public void AddFindings(string filePath, ImmutableArray<DocCommentFinding> findings)
            {
                if (findings.Any(finding => finding.kind != DocCommentFindingKind.Missing))
                {
                    findingFiles.Add(filePath);
                }
            }

            /// <summary>
            /// Groups the work by file. A file compiled twice (linked, or several target frameworks) is listed once,
            /// and an undocumented part of a partial member is listed only when no part is documented, then once.
            /// </summary>
            /// <returns>The files, ordered by path, items ordered by where they start.</returns>
            public IReadOnlyList<DocFileWork> ToFiles()
            {
                HashSet<(string FilePath, int Start)> places = new HashSet<(string FilePath, int Start)>();
                HashSet<(string? Assembly, string DocId)> undocumented = new HashSet<(string? Assembly, string DocId)>();
                return candidates
                    .OrderBy(candidate => candidate.Item.FilePath, StringComparer.Ordinal)
                    .ThenBy(candidate => candidate.Start)
                    .Where(candidate => !candidate.Missing || !documented.Contains((candidate.Assembly, candidate.Item.DocId)))
                    .Where(candidate => places.Add((candidate.Item.FilePath, candidate.Start)))
                    .Where(candidate => !candidate.Missing || undocumented.Add((candidate.Assembly, candidate.Item.DocId)))
                    .GroupBy(candidate => candidate.Item.FilePath, candidate => candidate.Item, StringComparer.Ordinal)
                    .Select(group => new DocFileWork(group.Key, group.ToList()))
                    .ToList();
            }
        }
    }
}
