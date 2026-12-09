// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// The checkout as the shared evidence collectors see it: the text files under the root and the entries of the data
    /// inventory. Reading the checkout once keeps every control looking at the same code.
    /// </summary>
    internal sealed class SharedEvidenceScan
    {
        /// <summary>
        /// The extensions read from the checkout.
        /// </summary>
        private static readonly string[] ScannedExtensions =
        {
            ".cs", ".ts", ".tsx", ".js", ".jsx", ".mjs", ".cjs", ".py", ".java", ".kt", ".kts", ".go", ".rb", ".php",
            ".swift", ".m", ".rs", ".scala", ".vue", ".svelte", ".sql", ".yaml", ".yml", ".json", ".toml", ".xml", ".md",
            ".txt", ".properties", ".config", ".gradle", ".html", ".cshtml", ".env", ".sh", ".ps1", ".bat", ".csproj",
            ".props", ".targets", ".lock", ".mod", ".sum", ".plist", ".gradle.kts"
        };

        /// <summary>
        /// The extensions counted as source code, so a document is never mistaken for an implementation.
        /// </summary>
        private static readonly string[] CodeExtensions =
        {
            ".cs", ".ts", ".tsx", ".js", ".jsx", ".mjs", ".cjs", ".py", ".java", ".kt", ".kts", ".go", ".rb", ".php",
            ".swift", ".m", ".rs", ".scala", ".vue", ".svelte"
        };

        /// <summary>
        /// The extensions counted as configuration, which a secret or a data store is just as likely to live in.
        /// </summary>
        private static readonly string[] ConfigExtensions =
        {
            ".yaml", ".yml", ".json", ".toml", ".xml", ".properties", ".config", ".gradle", ".csproj", ".props",
            ".targets", ".env", ".sh", ".ps1", ".bat", ".plist", ".kts"
        };

        /// <summary>
        /// The suffix a sample C# source file carries in this repository, so a fixture never sits in a checkout as a
        /// real <c>.cs</c> file that the library logging guard would read.
        /// </summary>
        private const string CsTextSuffix = ".cs.txt";

        /// <summary>
        /// The maximum number of files read from one checkout. A checkout over the limit fails the run: a partial read would
        /// report Pass, Fail or NotApplicable on evidence that was never looked at.
        /// </summary>
        private const int MaxScannedFiles = 4000;

        /// <summary>
        /// Creates a scan.
        /// </summary>
        /// <param name="context">The checkout the files were read from.</param>
        /// <param name="files">The files that were read.</param>
        /// <param name="inventory">The entries of the data inventory.</param>
        private SharedEvidenceScan(CollectorContext context, IReadOnlyList<ScannedFile> files, IReadOnlyList<PersonalDataEntry> inventory)
        {
            Context = context;
            Files = files;
            Inventory = inventory;
        }

        /// <summary>
        /// The checkout that was scanned.
        /// </summary>
        public CollectorContext Context { get; }

        /// <summary>
        /// Every file that was read.
        /// </summary>
        public IReadOnlyList<ScannedFile> Files { get; }

        /// <summary>
        /// The entries of the data inventory, in file order.
        /// </summary>
        public IReadOnlyList<PersonalDataEntry> Inventory { get; }

        /// <summary>
        /// Loads and parses the checkout once.
        /// </summary>
        /// <param name="context">The checkout to scan.</param>
        /// <returns>The scan.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> is null.</exception>
        /// <exception cref="InvalidOperationException">The checkout has more files than the scan reads.</exception>
        public static SharedEvidenceScan Load(CollectorContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            List<ScannedFile> files = new List<ScannedFile>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string path in context.FindFilesWithExtensions(ScannedExtensions))
            {
                if (!seen.Add(path))
                {
                    continue;
                }

                if (seen.Count > MaxScannedFiles)
                {
                    throw new InvalidOperationException(
                        "The checkout has more than " + MaxScannedFiles + " files to scan, so an audit would rest on partial evidence. "
                        + "Point --path at a smaller directory, or exclude generated and vendored folders.");
                }

                string text;
                if (context.TryReadTextFile(path, out text))
                {
                    files.Add(new ScannedFile(path, text));
                }
            }

            return new SharedEvidenceScan(context, files, DataInventoryParser.Parse(files));
        }

        /// <summary>
        /// Lists the source files of the checkout.
        /// </summary>
        /// <returns>The files whose extension is a code extension.</returns>
        public IEnumerable<ScannedFile> CodeFiles()
        {
            foreach (ScannedFile file in Files)
            {
                if (IsCode(file.Path))
                {
                    yield return file;
                }
            }
        }

        /// <summary>
        /// Lists the source and configuration files of the checkout, where a secret or a data store may live.
        /// </summary>
        /// <returns>The files whose extension is a code or configuration extension.</returns>
        public IEnumerable<ScannedFile> CodeOrConfigFiles()
        {
            foreach (ScannedFile file in Files)
            {
                if (IsCode(file.Path) || IsConfig(file.Path))
                {
                    yield return file;
                }
            }
        }

        /// <summary>
        /// Finds the first file that contains a token, ignoring case.
        /// </summary>
        /// <param name="token">The token to look for.</param>
        /// <returns>The file, or null when no file contains the token.</returns>
        public ScannedFile? FirstFileContaining(string token)
        {
            foreach (ScannedFile file in Files)
            {
                if (file.Contains(token))
                {
                    return file;
                }
            }

            return null;
        }

        /// <summary>
        /// Finds the first source or configuration file that contains a token, ignoring case.
        /// </summary>
        /// <param name="token">The token to look for.</param>
        /// <returns>The file, or null when no file contains the token.</returns>
        public ScannedFile? FirstCodeOrConfigContaining(string token)
        {
            foreach (ScannedFile file in CodeOrConfigFiles())
            {
                if (file.Contains(token))
                {
                    return file;
                }
            }

            return null;
        }

        /// <summary>
        /// Tells whether any read file contains a token, ignoring case.
        /// </summary>
        /// <param name="token">The token to look for.</param>
        /// <returns>True when the token occurs.</returns>
        public bool Contains(string token)
        {
            return FirstFileContaining(token) != null;
        }

        /// <summary>
        /// Builds a finding at the first source or configuration file that carries a token, or at the whole checkout
        /// when no file does.
        /// </summary>
        /// <param name="ruleId">The rule id.</param>
        /// <param name="severity">The severity.</param>
        /// <param name="message">What is wrong.</param>
        /// <param name="remediation">How to fix it.</param>
        /// <param name="token">The token whose file and line the finding should name, or null.</param>
        /// <returns>The finding.</returns>
        public Finding FindingAt(string ruleId, FindingSeverity severity, string message, string remediation, string? token)
        {
            Finding finding = new Finding
            {
                RuleId = ruleId,
                severity = severity,
                Message = message,
                Remediation = remediation,
                FilePath = string.Empty,
                line = 0
            };

            if (token != null)
            {
                ScannedFile? file = FirstCodeOrConfigContaining(token);
                if (file != null)
                {
                    finding.FilePath = file.Path;
                    finding.line = file.LineOf(token);
                }
            }

            return finding;
        }

        /// <summary>
        /// Tells whether a path is a source file.
        /// </summary>
        /// <param name="path">The repository relative path.</param>
        /// <returns>True when the extension is a code extension or the sample-source suffix.</returns>
        private static bool IsCode(string path)
        {
            if (path.EndsWith(CsTextSuffix, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return HasExtension(path, CodeExtensions);
        }

        /// <summary>
        /// Tells whether a path is a configuration file.
        /// </summary>
        /// <param name="path">The repository relative path.</param>
        /// <returns>True when the extension is a configuration extension.</returns>
        private static bool IsConfig(string path)
        {
            return HasExtension(path, ConfigExtensions);
        }

        /// <summary>
        /// Tells whether a path ends in one of the given extensions, ignoring case.
        /// </summary>
        /// <param name="path">The repository relative path.</param>
        /// <param name="extensions">The extensions to compare.</param>
        /// <returns>True when the path ends in one of them.</returns>
        private static bool HasExtension(string path, string[] extensions)
        {
            string extension = Path.GetExtension(path);
            foreach (string candidate in extensions)
            {
                if (string.Equals(extension, candidate, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
