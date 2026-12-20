// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// One personal data field declared in the checkout's data inventory, with where it was declared.
    /// </summary>
    internal sealed class PersonalDataEntry
    {
        /// <summary>
        /// The field the entry describes, for example <c>customer.email</c>.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [Newtonsoft.Json.JsonProperty(Order = 0)]
        public string Field { get; set; } = string.Empty;

        /// <summary>
        /// The repository relative path of the inventory file.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [Newtonsoft.Json.JsonProperty(Order = 4)]
        public string FilePath { get; set; } = string.Empty;

        /// <summary>
        /// The lawful basis the entry declares.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [Newtonsoft.Json.JsonProperty(Order = 3)]
        public string LawfulBasis { get; set; } = string.Empty;

        /// <summary>
        /// The one based line the entry starts on.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        [Newtonsoft.Json.JsonProperty(Order = 5)]
        public int line { get; set; }

        /// <summary>
        /// Why the field is processed.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [Newtonsoft.Json.JsonProperty(Order = 1)]
        public string Purpose { get; set; } = string.Empty;

        /// <summary>
        /// How long the field is kept.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [Newtonsoft.Json.JsonProperty(Order = 2)]
        public string Retention { get; set; } = string.Empty;
    }

    /// <summary>
    /// One kind of personal data detected in the source, with the first place it was found.
    /// </summary>
    internal sealed class DetectedField
    {
        /// <summary>
        /// Creates a detected field.
        /// </summary>
        /// <param name="name">The canonical field name.</param>
        /// <param name="filePath">The file it was first found in.</param>
        /// <param name="line">The one based line it was first found on.</param>
        public DetectedField(string name, string filePath, int line)
        {
            Name = name;
            FilePath = filePath;
            this.line = line;
        }

        /// <summary>
        /// The repository relative path of the file it was first found in.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string FilePath { get; }

        /// <summary>
        /// The one based line it was first found on.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public int line { get; }

        /// <summary>
        /// The canonical field name, for example <c>email</c>.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Name { get; }
    }

    /// <summary>
    /// The checkout as the GDPR audit sees it: the text files, the personal data fields the code handles and the
    /// entries of the data inventory. Reading the checkout once keeps every control looking at the same code.
    /// </summary>
    internal sealed class GdprProjectScan
    {
        /// <summary>
        /// The suffix a sample C# source file carries in this repository, so a fixture never sits in a checkout as a
        /// real <c>.cs</c> file that the library logging guard would read.
        /// </summary>
        private const string CsTextSuffix = ".cs.txt";

        /// <summary>
        /// The extensions counted as source files, so a document cannot be mistaken for a logging or retention
        /// implementation.
        /// </summary>
        private static readonly string[] CodeExtensions =
        {
            ".cs", ".ts", ".tsx", ".js", ".jsx", ".py", ".java", ".kt", ".kts", ".go", ".rb", ".php", ".swift", ".m",
            ".rs", ".scala", ".vue", ".svelte"
        };

        /// <summary>
        /// The personal data the audit looks for in source, each with the names it commonly carries.
        /// </summary>
        private static readonly FieldProbe[] FieldProbes =
        {
            new FieldProbe("email", @"\b(e-?mail|emailAddress)\b"),
            new FieldProbe("fullName", @"\b(fullName|firstName|lastName|surname|givenName)\b"),
            new FieldProbe("dateOfBirth", @"\b(dateOfBirth|birthDate|dob)\b"),
            new FieldProbe("ipAddress", @"\b(ipAddress|clientIp|remoteIp)\b"),
            new FieldProbe("phone", @"\b(phoneNumber|mobileNumber|phone|msisdn)\b"),
            new FieldProbe("postalAddress", @"\b(postalAddress|streetAddress|homeAddress)\b"),
            new FieldProbe("nationalId", @"\b(socialSecurityNumber|nationalId|ssn|taxId)\b"),
            new FieldProbe("passport", @"\b(passportNumber|passportId)\b"),
            new FieldProbe("iban", @"\b(iban|bankAccount)\b"),
            new FieldProbe("biometric", @"\b(biometric|fingerprint|faceId|facialRecognition)\b"),
            new FieldProbe("health", @"\b(healthData|medicalRecord|diagnosis)\b")
        };

        /// <summary>
        /// The file names the audit reads as the data inventory.
        /// </summary>
        private static readonly string[] InventoryFileNames =
        {
            "data-inventory.yaml", "data-inventory.yml", "personal-data-inventory.yaml", "personal-data-inventory.yml"
        };

        /// <summary>
        /// The extensions read from the checkout.
        /// </summary>
        private static readonly string[] ScannedExtensions =
        {
            ".cs", ".ts", ".tsx", ".js", ".jsx", ".py", ".java", ".kt", ".kts", ".go", ".rb", ".php", ".swift", ".m",
            ".rs", ".scala", ".vue", ".svelte", ".sql", ".yaml", ".yml", ".json", ".toml", ".xml", ".md", ".txt",
            ".properties", ".config", ".gradle", ".html", ".cshtml", ".env"
        };

        /// <summary>
        /// Creates a scan.
        /// </summary>
        /// <param name="context">The checkout the files were read from.</param>
        /// <param name="files">The files that were read.</param>
        /// <param name="inventory">The entries of the data inventory.</param>
        /// <param name="detectedFields">The personal data fields found in source.</param>
        private GdprProjectScan(
            CollectorContext context,
            IReadOnlyList<ScannedFile> files,
            IReadOnlyList<PersonalDataEntry> inventory,
            IReadOnlyList<DetectedField> detectedFields)
        {
            Context = context;
            Files = files;
            Inventory = inventory;
            DetectedFields = detectedFields;
        }

        /// <summary>
        /// The checkout that was scanned.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public CollectorContext Context { get; }

        /// <summary>
        /// The personal data fields found in source, one entry per kind.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public IReadOnlyList<DetectedField> DetectedFields { get; }

        /// <summary>
        /// Every file that was read.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IReadOnlyList<ScannedFile> Files { get; }

        /// <summary>
        /// The entries of the data inventory, in file order.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public IReadOnlyList<PersonalDataEntry> Inventory { get; }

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
        /// Tells whether any read file contains a token, ignoring case.
        /// </summary>
        /// <param name="token">The token to look for.</param>
        /// <returns>True when the token occurs.</returns>
        public bool Contains(string token)
        {
            return FirstFileContaining(token) != null;
        }

        /// <summary>
        /// Builds a finding at the first file that carries a token, or at the whole checkout when no file does.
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
                ScannedFile? file = FirstFileContaining(token);
                if (file != null)
                {
                    finding.FilePath = file.Path;
                    finding.line = file.LineOf(token);
                }
            }

            return finding;
        }

        /// <summary>
        /// Finds the first source file that contains a token, ignoring case.
        /// </summary>
        /// <param name="token">The token to look for.</param>
        /// <returns>The file, or null when no source file contains the token.</returns>
        public ScannedFile? FirstCodeFileContaining(string token)
        {
            foreach (ScannedFile file in CodeFiles())
            {
                if (file.Contains(token))
                {
                    return file;
                }
            }

            return null;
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
        /// Loads and parses the checkout once.
        /// </summary>
        /// <param name="context">The checkout to scan.</param>
        /// <returns>The scan.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> is null.</exception>
        /// <exception cref="InvalidOperationException">The checkout has more files than <see cref="ScanOptions.MaxScannedFiles"/> allows.</exception>
        public static GdprProjectScan Load(CollectorContext context)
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

                if (seen.Count > context.Options.MaxScannedFiles)
                {
                    throw ScanLimit.Exceeded(context);
                }

                if (context.IsScannable(path))
                {
                    files.Add(new ScannedFile(path, context));
                }
            }

            List<PersonalDataEntry> inventory = ParseInventory(files);
            List<DetectedField> detectedFields = DetectFields(files);
            return new GdprProjectScan(context, files, inventory, detectedFields);
        }

        /// <summary>
        /// Lists the production source files of the checkout: code files outside test projects and test folders. A
        /// baseline JSON, a document or a test that names a right is not an endpoint, so evidence that a feature exists is
        /// read only from these files.
        /// </summary>
        /// <returns>The code files that are not test code.</returns>
        public IEnumerable<ScannedFile> ProductionCodeFiles()
        {
            foreach (ScannedFile file in CodeFiles())
            {
                if (!TestSourcePath.IsTestSource(file.Path))
                {
                    yield return file;
                }
            }
        }

        /// <summary>
        /// Applies one <c>key: value</c> line to an inventory entry.
        /// </summary>
        /// <param name="entry">The entry being read.</param>
        /// <param name="line">The trimmed line.</param>
        private static void ApplyInventoryField(PersonalDataEntry entry, string line)
        {
            int separator = line.IndexOf(':');
            if (separator <= 0)
            {
                return;
            }

            string key = line.Substring(0, separator).Trim();
            string value = line.Substring(separator + 1).Trim().Trim('"', '\'');
            if (string.Equals(key, "field", StringComparison.OrdinalIgnoreCase))
            {
                entry.Field = value;
            }
            else if (string.Equals(key, "purpose", StringComparison.OrdinalIgnoreCase))
            {
                entry.Purpose = value;
            }
            else if (string.Equals(key, "retention", StringComparison.OrdinalIgnoreCase))
            {
                entry.Retention = value;
            }
            else if (string.Equals(key, "lawfulBasis", StringComparison.OrdinalIgnoreCase)
                || string.Equals(key, "lawful-basis", StringComparison.OrdinalIgnoreCase)
                || string.Equals(key, "lawful_basis", StringComparison.OrdinalIgnoreCase))
            {
                entry.LawfulBasis = value;
            }
        }

        /// <summary>
        /// Finds the personal data kinds the source handles, one entry per kind.
        /// </summary>
        /// <param name="files">The scanned files.</param>
        /// <returns>The detected fields.</returns>
        private static List<DetectedField> DetectFields(IReadOnlyList<ScannedFile> files)
        {
            List<DetectedField> detected = new List<DetectedField>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (ScannedFile file in files)
            {
                if (!IsCode(file.Path))
                {
                    continue;
                }

                foreach (FieldProbe probe in FieldProbes)
                {
                    if (seen.Contains(probe.Name))
                    {
                        continue;
                    }

                    Match match = probe.Pattern.Match(file.Text);
                    if (!match.Success)
                    {
                        continue;
                    }

                    seen.Add(probe.Name);
                    detected.Add(new DetectedField(probe.Name, file.Path, file.LineOf(match.Value)));
                }
            }

            return detected;
        }

        /// <summary>
        /// Tells whether a path is a source file.
        /// </summary>
        /// <param name="path">The repository relative path.</param>
        /// <returns>True when the extension is a code extension.</returns>
        private static bool IsCode(string path)
        {
            if (path.EndsWith(CsTextSuffix, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            string extension = Path.GetExtension(path);
            foreach (string candidate in CodeExtensions)
            {
                if (string.Equals(extension, candidate, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Tells whether a path names a data inventory file.
        /// </summary>
        /// <param name="path">The repository relative path.</param>
        /// <returns>True when the file name is one of the inventory names.</returns>
        private static bool IsInventoryFile(string path)
        {
            string name = Path.GetFileName(path);
            foreach (string candidate in InventoryFileNames)
            {
                if (string.Equals(name, candidate, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Reads the data inventory from the files that carry one.
        /// </summary>
        /// <param name="files">The scanned files.</param>
        /// <returns>The entries, in file order.</returns>
        private static List<PersonalDataEntry> ParseInventory(IReadOnlyList<ScannedFile> files)
        {
            List<PersonalDataEntry> entries = new List<PersonalDataEntry>();
            foreach (ScannedFile file in files)
            {
                if (!IsInventoryFile(file.Path))
                {
                    continue;
                }

                PersonalDataEntry? current = null;
                string[] lines = file.Text.Split('\n');
                for (int i = 0; i < lines.Length; i++)
                {
                    string trimmed = lines[i].Trim();
                    if (trimmed.Length == 0 || trimmed.StartsWith("#", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    string item = trimmed;
                    if (trimmed.StartsWith("- ", StringComparison.Ordinal))
                    {
                        if (current != null)
                        {
                            entries.Add(current);
                        }

                        current = new PersonalDataEntry { FilePath = file.Path, line = i + 1 };
                        item = trimmed.Substring(2).Trim();
                    }

                    if (current != null)
                    {
                        ApplyInventoryField(current, item);
                    }
                }

                if (current != null)
                {
                    entries.Add(current);
                }
            }

            return entries;
        }

        /// <summary>
        /// One kind of personal data and the names it carries in source.
        /// </summary>
        private sealed class FieldProbe
        {
            /// <summary>
            /// Creates a probe.
            /// </summary>
            /// <param name="name">The canonical field name.</param>
            /// <param name="pattern">The regular expression that finds it.</param>
            public FieldProbe(string name, string pattern)
            {
                Name = name;
                Pattern = new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));
            }

            /// <summary>
            /// The canonical field name.
            /// </summary>
            public string Name { get; }

            /// <summary>
            /// The regular expression that finds it.
            /// </summary>
            public Regex Pattern { get; }
        }
    }
}
