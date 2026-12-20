// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// The markers the ISO/IEC 27001 collectors share, kept in one place so the calendar of checks cannot drift apart.
    /// </summary>
    internal static class IsoPracticeMarkers
    {
        /// <summary>
        /// The markers that show an endpoint or route exists.
        /// </summary>
        public static readonly string[] EndpointTokens =
        {
            "[HttpGet", "[HttpPost", "[HttpPut", "[HttpDelete", "MapGet(", "MapPost(", "MapPut(", "MapDelete(",
            "app.get(", "app.post(", "router.get(", "router.post(", "@app.route", "@get(", "@post(", "@requestmapping",
            "httpTrigger", "[route(", "httplistener"
        };

        /// <summary>
        /// The markers that show a privileged route, which needs a role or policy guard.
        /// </summary>
        public static readonly string[] PrivilegedRouteTokens = { "/admin", "admin/", "/root", "/superuser", "/internal/" };

        /// <summary>
        /// The markers that show a role, permission or policy guard on a route.
        /// </summary>
        public static readonly string[] GuardTokens =
        {
            "[authorize(roles", "[authorize(policy", "requireauthorization(", "requirerole(", "requireclaim(",
            "isinrole(", "hasrole(", "hasanyrole(", "hasauthority(", "haspermission(", "requirepermission(",
            "@preauthorize", "@rolesallowed", "@secured(", "permission_classes", "@roles_required", "@roles_accepted"
        };

        /// <summary>
        /// The markers that show strong authentication: a key derivation function, PKCE or a second factor.
        /// </summary>
        public static readonly string[] StrongAuthenticationTokens =
        {
            "code_challenge", "code_verifier", "pkce", "mfa", "totp", "webauthn", "argon2", "bcrypt", "pbkdf2", "scrypt",
            "passwordhash", "verifyhashedpassword", "hash_equals", "hashpassword"
        };

        /// <summary>
        /// The markers that show the checkout authenticates at all.
        /// </summary>
        public static readonly string[] AuthenticationTokens =
        {
            "addauthentication", "useauthentication", "jwtbearer", "jwt", "oauth", "openidconnect", "passport",
            "signin", "login", "password"
        };

        /// <summary>
        /// Matches a stored credential compared as plain text instead of through a key derivation function.
        /// </summary>
        public static readonly Regex PlaintextCredentialComparison = new Regex(
            @"\b(?:password|passwd|pwd|secret)\b\s*(?:==|===|!=|!==)\s*(?!null\b|true\b|false\b)[A-Za-z_][\w.]*",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

        /// <summary>
        /// The insecure defaults that a hardened baseline would not ship, in a configuration file or in code alike:
        /// debug mode on, a detailed error page, any-origin CORS, a skipped certificate check. These name a call or a
        /// setting that is insecure wherever it appears.
        /// </summary>
        private const string InsecureDefaultPattern =
            @"""(?:debug|debugmode)""\s*:\s*true|\bdebug\s*=\s*true|\benabledetailederrors\b|\benabledeveloperexceptionpage\b"
                + @"|\ballowanyorigin\b|\binsecureskipverify\b|\bverifyssl\s*=\s*false";

        /// <summary>
        /// Matches an insecure default in a configuration file, where <c>"httpOnly": false</c> is a setting a hardened
        /// baseline would not ship.
        /// </summary>
        public static readonly Regex InsecureConfigurationDefault = new Regex(
            InsecureDefaultPattern + @"|\bhttponly\b""?\s*:\s*false",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

        /// <summary>
        /// Matches an insecure default in code. A named argument such as <c>httpOnly: false</c> is a call argument and
        /// not a configuration default: a CSRF double-submit cookie must stay readable by script, so the cookie flag is
        /// not part of this pattern.
        /// </summary>
        public static readonly Regex InsecureCodeDefault = new Regex(
            InsecureDefaultPattern,
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

        /// <summary>
        /// The configuration file extensions and names that count as a configuration baseline.
        /// </summary>
        public static readonly string[] ConfigurationExtensions = { ".json", ".yml", ".yaml", ".toml", ".config", ".properties", ".ini", ".conf" };

        /// <summary>
        /// Matches a secret or credential word that is passed as an argument, so the word is followed by an argument
        /// separator. The call that receives it is found by walking outwards through the parentheses, so a log call that
        /// sits inside a condition, a lambda or another call is judged by its own argument list.
        /// </summary>
        public static readonly Regex SecretArgument = new Regex(
            @"\b(?<secret>password|passwd|secret|apikey|accesstoken|refreshtoken|privatekey|ssn|creditcard|cardnumber)\s*[,)]",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

        /// <summary>
        /// Matches a method or record declaration, so a secret in a parameter list is a helper signature and not a value
        /// that reaches a log. The parameter list is captured, so the body of the declaration is still checked.
        /// </summary>
        private static readonly Regex DeclarationPattern = new Regex(
            @"^\s*(?:\[[^\]]*\]\s*)*(?:"
                + @"(?:(?:public|private|protected|internal|static|virtual|override|abstract|sealed|async|partial|extern|unsafe|new|readonly)\s+)+[\w<>\[\],\.\?]+\s+\w+\s*\((?<parameters>[^)]*)\)"
                + @"|(?:record|class|struct|interface)\s+\w+\s*\((?<parameters>[^)]*)\)"
                + @")",
            RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

        /// <summary>
        /// Tells whether a line holds only a comment, so text that is prose is not mistaken for code.
        /// </summary>
        /// <param name="line">The line to read.</param>
        /// <returns>True when the line is a comment.</returns>
        public static bool IsCommentLine(string line)
        {
            string trimmed = line.Trim();
            return trimmed.StartsWith("//", StringComparison.Ordinal)
                || trimmed.StartsWith("/*", StringComparison.Ordinal)
                || trimmed.StartsWith("*", StringComparison.Ordinal)
                || trimmed.StartsWith("#", StringComparison.Ordinal);
        }

        /// <summary>
        /// Takes the name of the called method from a call such as <c>_logger.LogError</c>, so the receiver
        /// <c>_logger</c> is dropped and the name that writes the line remains.
        /// </summary>
        /// <param name="call">The call chain as the matcher captured it.</param>
        /// <returns>The called name, without its receiver.</returns>
        private static string CalledName(string call)
        {
            int lastDot = call.LastIndexOf('.');
            return lastDot < 0 ? call.Trim() : call.Substring(lastDot + 1).Trim();
        }

        /// <summary>
        /// Reads the name of the call whose parenthesis is at the given index, so <c>_logger.LogError(</c> reads as
        /// <c>LogError</c>.
        /// </summary>
        /// <param name="code">The line of code.</param>
        /// <param name="openParen">The index of the parenthesis that opens the call.</param>
        /// <returns>The called name without its receiver, or the empty string when no name precedes the parenthesis.</returns>
        private static string CallNameBefore(string code, int openParen)
        {
            int end = openParen;
            while (end > 0 && char.IsWhiteSpace(code[end - 1]))
            {
                end--;
            }

            int start = end;
            while (start > 0 && (char.IsLetterOrDigit(code[start - 1]) || code[start - 1] == '_' || code[start - 1] == '.'))
            {
                start--;
            }

            return start == end ? string.Empty : CalledName(code.Substring(start, end - start));
        }

        /// <summary>
        /// Finds the brace that closes the interpolation hole that starts at the given index.
        /// </summary>
        /// <param name="line">The line to read.</param>
        /// <param name="open">The index of the opening brace.</param>
        /// <returns>The index of the closing brace, or the last index of the line when the hole is not closed.</returns>
        private static int ClosingBrace(string line, int open)
        {
            int depth = 0;
            for (int i = open; i < line.Length; i++)
            {
                if (line[i] == '{')
                {
                    depth++;
                }
                else if (line[i] == '}')
                {
                    depth--;
                    if (depth == 0)
                    {
                        return i;
                    }
                }
            }

            return line.Length - 1;
        }

        /// <summary>
        /// Walks the calls that enclose an argument from the innermost outwards and stops at the first call whose name
        /// decides the answer: a log call writes the value and a safe call removes it. A call whose name is neither is
        /// passed over, so <c>if (x) Console.WriteLine(password);</c>,
        /// <c>await Task.Run(() =&gt; _logger.LogWarning("k {0}", apiKey));</c> and <c>return Wrap(log.Error(secret));</c>
        /// each reach the log call that writes the value.
        /// </summary>
        /// <param name="code">The line of code, with its string literals already stripped.</param>
        /// <param name="argumentIndex">The index of the secret argument.</param>
        /// <returns>True when the argument reaches a log call before any safe call encloses it.</returns>
        private static bool LeavesThroughLogCall(string code, int argumentIndex)
        {
            int depth = 0;
            for (int i = argumentIndex - 1; i >= 0; i--)
            {
                char current = code[i];
                if (current == ')')
                {
                    depth++;
                    continue;
                }

                if (current != '(')
                {
                    continue;
                }

                if (depth > 0)
                {
                    depth--;
                    continue;
                }

                string name = CallNameBefore(code, i);
                if (name.Length == 0)
                {
                    continue;
                }

                if (SecretMarkers.IsSafeCallName(name))
                {
                    return false;
                }

                if (LoggingMarkers.IsLogCallName(name))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Replaces the content of every string literal with nothing, keeping the interpolation holes as a parenthesised
        /// expression. The word <c>password</c> in a message is then gone, while <c>{password}</c> still reads as an
        /// argument, so an interpolated secret still fails.
        /// </summary>
        /// <param name="line">The line to strip.</param>
        /// <returns>The line without string literal text.</returns>
        private static string StripStringLiterals(string line)
        {
            StringBuilder kept = new StringBuilder(line.Length);
            int i = 0;
            while (i < line.Length)
            {
                char current = line[i];
                if (current != '"')
                {
                    kept.Append(current);
                    i++;
                    continue;
                }

                if (i + 2 < line.Length && line[i + 1] == '"' && line[i + 2] == '"')
                {
                    int rawEnd = line.IndexOf("\"\"\"", i + 3, StringComparison.Ordinal);
                    kept.Append("\"\"");
                    i = rawEnd < 0 ? line.Length : rawEnd + 3;
                    continue;
                }

                bool verbatim = (i > 0 && line[i - 1] == '@') || (i > 1 && line[i - 1] == '$' && line[i - 2] == '@');
                bool interpolated = (i > 0 && line[i - 1] == '$') || (i > 1 && line[i - 1] == '@' && line[i - 2] == '$');

                kept.Append('"');
                i++;
                while (i < line.Length)
                {
                    char c = line[i];
                    if (verbatim)
                    {
                        if (c == '"')
                        {
                            if (i + 1 < line.Length && line[i + 1] == '"')
                            {
                                i += 2;
                                continue;
                            }

                            i++;
                            break;
                        }
                    }
                    else
                    {
                        if (c == '\\')
                        {
                            i += 2;
                            continue;
                        }

                        if (c == '"')
                        {
                            i++;
                            break;
                        }
                    }

                    if (!interpolated || c != '{')
                    {
                        i++;
                        continue;
                    }

                    if (i + 1 < line.Length && line[i + 1] == '{')
                    {
                        i += 2;
                        continue;
                    }

                    int holeEnd = ClosingBrace(line, i);
                    kept.Append('(');
                    int holeLength = holeEnd - i - 1;
                    if (holeLength > 0)
                    {
                        kept.Append(line, i + 1, holeLength);
                    }

                    kept.Append(')');
                    i = holeEnd + 1;
                }
            }

            return kept.ToString();
        }

        /// <summary>
        /// The markers that show input is validated against an explicit requirement.
        /// </summary>
        public static readonly string[] ValidationTokens =
        {
            "validate(", "isvalid", "validator", "modelstate", "sanitiz", "escape(", "schema validation", "zod",
            "joi.", "pydantic"
        };

        /// <summary>
        /// Matches a string literal that holds a SQL shape and is then concatenated: "select ... from", "insert into",
        /// "update &lt;table&gt; set" or "delete from" before the closing quote and the '+'. A message that only contains
        /// one of those verbs, such as "delete:" or "could not update ", is not a query and does not match.
        /// </summary>
        private const string QueryShapeConcatenationPattern =
            @"(?i)\b(?:(?:select)\b[^;""\r\n]*\bfrom\b|(?:insert)\s+into\b|(?:update)\s+[^\s"";]+\s+set\b|(?:delete)\s+from\b)"
                + @"[^;""\r\n]*[""]\s*\+\s*(?![""])";

        /// <summary>
        /// Matches a string literal that holds a query verb and is concatenated where it flows into a known query sink,
        /// so a statement built in pieces is still reported even when no single literal carries the whole shape.
        /// </summary>
        private const string QuerySinkConcatenationPattern =
            @"(?i)(?:\bsqlcommand\b|\bfromsqlraw\b|\bexecutesqlraw\b|\bcursor\.execute\b|\.query\s*\()[^;\r\n]*"
                + @"\b(?:select|insert|update|delete)\b[^;""\r\n]*[""]\s*\+\s*(?![""])";

        /// <summary>
        /// Tells whether a line passes a secret to a log call, which needs a real argument and not the word alone.
        /// Message text is stripped first, so <c>"... (wrong current password)"</c> is not an argument. A secret that is
        /// only a parameter of a helper declaration is not a leak either, as <c>LogFingerprint(string? secret) =&gt;</c>
        /// keeps the value out of the log. The call that receives the argument is found by walking the parentheses outwards,
        /// so a log call nested in a condition, a lambda or another call is found, and each call is judged by its own name:
        /// a constructor or a verify call whose name only starts with a log word is not a log call, and a call that hashes,
        /// fingerprints or masks the value keeps it safe.
        /// </summary>
        /// <param name="line">The line of code.</param>
        /// <returns>True when the line passes a secret value to a log or print call.</returns>
        public static bool LeaksSecret(string line)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                return false;
            }

            string code = StripStringLiterals(line);
            MatchCollection arguments = SecretArgument.Matches(code);
            if (arguments.Count == 0)
            {
                return false;
            }

            int parametersEnd = -1;
            Match declaration = DeclarationPattern.Match(code);
            if (declaration.Success)
            {
                Group parameters = declaration.Groups["parameters"];
                parametersEnd = parameters.Index + parameters.Length;
            }

            foreach (Match argument in arguments)
            {
                int secretIndex = argument.Groups["secret"].Index;
                if (secretIndex < parametersEnd)
                {
                    continue;
                }

                if (LeavesThroughLogCall(code, secretIndex))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The dangerous coding patterns that secure coding prohibits: dynamic evaluation, an unsafe HTML sink, shell
        /// execution and a query built by concatenation that has a SQL shape or reaches a query sink.
        /// </summary>
        public static readonly Regex[] DangerousPatterns =
        {
            new Regex(@"\beval\s*\(", RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2)),
            new Regex(@"dangerouslySetInnerHTML", RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2)),
            new Regex(@"\.innerHTML\s*=", RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2)),
            new Regex(@"pickle\.loads\s*\(", RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2)),
            new Regex(@"os\.system\s*\(", RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2)),
            new Regex(QueryShapeConcatenationPattern, RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2)),
            new Regex(QuerySinkConcatenationPattern, RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2))
        };

        /// <summary>
        /// The markers that show a pipeline tests or builds every change.
        /// </summary>
        public static readonly string[] TriggerTokens = { "pull_request", "merge_request", "on: push", "push:" };

        /// <summary>
        /// The markers that show the pipeline runs a test or a build.
        /// </summary>
        public static readonly string[] JobTokens = { "test", "build", "dotnet", "npm", "pytest", "mvn", "gradle" };

        /// <summary>
        /// The markers that show a change needs a second person's review.
        /// </summary>
        public static readonly string[] ReviewTokens =
        {
            "required_pull_request_reviews", "required_approving_review_count", "required_reviewers",
            "required reviewers", "review required", "codeowners"
        };

        /// <summary>
        /// The code owner files that require a second person's review of a change.
        /// </summary>
        public static readonly string[] ReviewFileNames =
        {
            ".github/CODEOWNERS", ".github/codeowners", "CODEOWNERS", "docs/CODEOWNERS"
        };

        /// <summary>
        /// The markers that show a security scanner runs over the change.
        /// </summary>
        public static readonly string[] SecurityScannerTokens =
        {
            "codeql", "semgrep", "sonarqube", "sonar-scanner", "snyk", "bandit", "gosec", "zaproxy", "owasp", "sast",
            "dast", "dependabot", "renovate", "npm audit", "dotnet list package --vulnerable", "trivy", "osv-scanner",
            "gitleaks", "trufflehog", "security scan", "security-scan"
        };

        /// <summary>
        /// The markers that show the code handles personal or confidential data.
        /// </summary>
        public static readonly string[] DataTokens =
        {
            "email", "phone", "postaladdress", "dateofbirth", "socialsecurity", "ssn", "patient", "diagnosis",
            "medicalrecord", "healthdata", "creditcard", "accountnumber", "fullname"
        };

        /// <summary>
        /// The dependency manifest names that inventory the components a checkout relies on.
        /// </summary>
        public static readonly string[] ManifestNames =
        {
            "package.json", "package-lock.json", "yarn.lock", "pnpm-lock.yaml", "requirements.txt", "pyproject.toml",
            "poetry.lock", "pipfile", "go.mod", "go.sum", "gemfile", "composer.json", "composer.lock", "podfile",
            "build.gradle", "pom.xml", "cargo.toml", "cargo.lock", "packages.lock.json", "directory.packages.props",
            "package.swift"
        };
    }

    /// <summary>
    /// Passes when the checkout inventories its information assets through a data or asset inventory, or through a
    /// dependency manifest, and fails when the code handles data but lists nothing.
    /// </summary>
    internal sealed class IsoAssetInventoryCollector : SharedCollector
    {
        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public IsoAssetInventoryCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Passes on an inventory or manifest, fails on data handling with neither, and is not applicable otherwise.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            ScannedFile? inventory = FindInventory();
            if (inventory != null)
            {
                Pass(
                    result,
                    "An inventory lists the checkout's information assets.",
                    inventory.Path,
                    Math.Max(1, inventory.LineOfAny("field", "asset", "inventory")));
                return;
            }

            ScannedFile? manifest = FindManifest();
            if (manifest != null)
            {
                Pass(result, "A dependency manifest inventories the components the checkout relies on.", manifest.Path, 1);
                return;
            }

            ScannedFile? data = FirstDataFile();
            if (data != null)
            {
                Fail(result, InFile(
                    data.Path,
                    Math.Max(1, data.LineOfAny(IsoPracticeMarkers.DataTokens)),
                    FindingSeverity.High,
                    "The code handles data but the checkout holds no data or asset inventory and no dependency manifest, so nothing lists what the service relies on."));
                return;
            }

            NotApplicable(result, "The checkout handles no inventoriable data and holds no dependency manifest, so there is no asset inventory to check.");
        }

        /// <summary>
        /// Finds a data, personal data or asset inventory.
        /// </summary>
        /// <returns>The inventory file, or null.</returns>
        private ScannedFile? FindInventory()
        {
            foreach (ScannedFile file in Scan.Files)
            {
                string name = Path.GetFileName(file.Path);
                if (DataInventoryParser.IsInventoryFile(file.Path)
                    || name.IndexOf("asset-inventory", StringComparison.OrdinalIgnoreCase) >= 0
                    || name.IndexOf("asset_inventory", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return file;
                }
            }

            return null;
        }

        /// <summary>
        /// Finds a dependency manifest.
        /// </summary>
        /// <returns>The manifest, or null.</returns>
        private ScannedFile? FindManifest()
        {
            foreach (ScannedFile file in Scan.Files)
            {
                string name = Path.GetFileName(file.Path);
                foreach (string manifest in IsoPracticeMarkers.ManifestNames)
                {
                    if (string.Equals(name, manifest, StringComparison.OrdinalIgnoreCase))
                    {
                        return file;
                    }
                }

                if (file.Path.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
                {
                    return file;
                }
            }

            return null;
        }

        /// <summary>
        /// Finds the first source file that handles data.
        /// </summary>
        /// <returns>The file, or null.</returns>
        private ScannedFile? FirstDataFile()
        {
            foreach (ScannedFile file in Scan.CodeFiles())
            {
                if (IsTestSource(file.Path))
                {
                    continue;
                }

                foreach (string token in IsoPracticeMarkers.DataTokens)
                {
                    if (file.Contains(token))
                    {
                        return file;
                    }
                }
            }

            return null;
        }
    }

    /// <summary>
    /// Passes when the data inventory classifies its fields, fails when it declares fields without a classification,
    /// and does not apply when the checkout declares no inventory.
    /// </summary>
    internal sealed class IsoClassificationCollector : SharedCollector
    {
        /// <summary>
        /// The markers that show a classification is declared.
        /// </summary>
        private static readonly string[] ClassificationTokens = { "classification:", "sensitivity:", "data-class:", "data_class:" };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public IsoClassificationCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Passes on a classified inventory, fails on an unclassified one, and is not applicable without an inventory.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            ScannedFile? inventory = FirstInventory();
            if (inventory == null)
            {
                NotApplicable(result, "The checkout declares no data inventory, so there is no classified data to check; the data inventory control covers the missing inventory.");
                return;
            }

            string? token = FirstTokenIn(inventory, ClassificationTokens);
            if (token != null)
            {
                Pass(result, "The data inventory classifies its information ('" + token + "').", inventory.Path, Math.Max(1, inventory.LineOf(token)));
                return;
            }

            int line = Scan.Inventory.Count > 0 ? Scan.Inventory[0].line : 1;
            Fail(result, InFile(
                inventory.Path,
                Math.Max(1, line),
                FindingSeverity.High,
                "The data inventory declares its fields but no classification, so nobody can tell which fields are confidential."));
        }

        /// <summary>
        /// Finds the first data inventory file.
        /// </summary>
        /// <returns>The file, or null.</returns>
        private ScannedFile? FirstInventory()
        {
            foreach (ScannedFile file in Scan.Files)
            {
                if (DataInventoryParser.IsInventoryFile(file.Path))
                {
                    return file;
                }
            }

            return null;
        }
    }

    /// <summary>
    /// Passes when an administrative route carries a role or policy guard, fails when it is exposed without one, and
    /// does not apply when the checkout exposes no privileged route.
    /// </summary>
    internal sealed class IsoPrivilegedAccessCollector : SharedCollector
    {
        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public IsoPrivilegedAccessCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Reports a privileged route without a guard, passes on a guarded one, and is not applicable without one.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            ScannedFile? privileged = null;
            int line = 0;
            foreach (ScannedFile file in Scan.CodeOrConfigFiles())
            {
                if (IsTestSource(file.Path))
                {
                    continue;
                }

                string[] lines = file.Text.Split('\n');
                for (int i = 0; i < lines.Length; i++)
                {
                    if (Contains(lines[i], IsoPracticeMarkers.EndpointTokens) && Contains(lines[i], IsoPracticeMarkers.PrivilegedRouteTokens))
                    {
                        privileged = file;
                        line = i + 1;
                        break;
                    }
                }

                if (privileged != null)
                {
                    break;
                }
            }

            if (privileged == null)
            {
                NotApplicable(result, "The checkout exposes no privileged route, so privileged access rights do not apply to its code.");
                return;
            }

            ScannedFile? guard = FirstCodeOrConfigWith(IsoPracticeMarkers.GuardTokens, out string? guardToken);
            if (guard != null && guardToken != null)
            {
                Pass(result, "A privileged route is guarded by a role or policy check ('" + guardToken + "').", guard.Path, guard.LineOf(guardToken));
                return;
            }

            Fail(result, InFile(
                privileged.Path,
                line,
                FindingSeverity.High,
                "An administrative route is exposed but no role or policy check was found, so any caller that reaches it has privileged access."));
        }

        /// <summary>
        /// Tells whether a line carries one of the tokens, ignoring case.
        /// </summary>
        /// <param name="line">The line to read.</param>
        /// <param name="tokens">The tokens to look for.</param>
        /// <returns>True when one token occurs.</returns>
        private static bool Contains(string line, string[] tokens)
        {
            foreach (string token in tokens)
            {
                if (line.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>
    /// Fails when a stored credential is compared as plain text, passes when strong authentication is configured, asks
    /// for a review when authentication exists without one, and does not apply when nothing authenticates.
    /// </summary>
    internal sealed class IsoSecureAuthenticationCollector : SharedCollector
    {
        /// <summary>
        /// The maximum number of findings one control reports.
        /// </summary>
        private const int MaxFindings = 20;

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public IsoSecureAuthenticationCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Reports plaintext credential comparisons, then a missing strong factor, then a pass.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            int reported = 0;
            foreach (ScannedFile file in Scan.CodeFiles())
            {
                if (IsTestSource(file.Path))
                {
                    continue;
                }

                string[] lines = file.Text.Split('\n');
                for (int i = 0; i < lines.Length && reported < MaxFindings; i++)
                {
                    string trimmed = lines[i].Trim();
                    if (trimmed.StartsWith("//", StringComparison.Ordinal)
                        || trimmed.StartsWith("*", StringComparison.Ordinal)
                        || trimmed.StartsWith("#", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    if (!IsoPracticeMarkers.PlaintextCredentialComparison.IsMatch(lines[i]))
                    {
                        continue;
                    }

                    result.status = ControlStatus.Fail;
                    result.Findings.Add(InFile(
                        file.Path,
                        i + 1,
                        FindingSeverity.Critical,
                        "A credential is compared as plain text, so the stored value is readable and the comparison leaks its length; store and verify a key derivation function instead."));
                    reported++;
                }
            }

            if (result.Findings.Count > 0)
            {
                return;
            }

            ScannedFile? strong = FirstNonTestWith(IsoPracticeMarkers.StrongAuthenticationTokens, out string? strongToken);
            if (strong != null && strongToken != null)
            {
                Pass(result, "Authentication uses a strong factor or a key derivation function ('" + strongToken + "').", strong.Path, strong.LineOf(strongToken));
                return;
            }

            ScannedFile? authentication = FirstNonTestWith(IsoPracticeMarkers.AuthenticationTokens, out string? authenticationToken);
            if (authentication == null || authenticationToken == null)
            {
                NotApplicable(result, "The checkout authenticates nothing, so secure authentication does not apply to its code.");
                return;
            }

            Partial(result, InFile(
                authentication.Path,
                authentication.LineOf(authenticationToken),
                FindingSeverity.Medium,
                "Authentication is configured but no strong-authentication marker (PKCE, MFA, TOTP, WebAuthn or a key derivation function) was found."));
        }

        /// <summary>
        /// Finds the first source or configuration file outside a test harness that contains one of the tokens, so a test
        /// helper that proves a comparison cannot make the checkout look as if it authenticates.
        /// </summary>
        /// <param name="tokens">The tokens to look for.</param>
        /// <param name="token">The token found in the file, or null.</param>
        /// <returns>The file, or null.</returns>
        private ScannedFile? FirstNonTestWith(string[] tokens, out string? token)
        {
            foreach (ScannedFile file in Scan.CodeOrConfigFiles())
            {
                if (IsTestSource(file.Path))
                {
                    continue;
                }

                token = FirstTokenIn(file, tokens);
                if (token != null)
                {
                    return file;
                }
            }

            token = null;
            return null;
        }
    }

    /// <summary>
    /// Fails on an insecure configuration default, passes when a configuration baseline exists, and does not apply when
    /// the checkout carries no configuration.
    /// </summary>
    internal sealed class IsoConfigurationManagementCollector : SharedCollector
    {
        /// <summary>
        /// The maximum number of findings one control reports.
        /// </summary>
        private const int MaxFindings = 20;

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public IsoConfigurationManagementCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Reports insecure defaults, passes on a configuration baseline and is not applicable otherwise.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            int reported = 0;
            foreach (ScannedFile file in Scan.CodeOrConfigFiles())
            {
                if (IsTestSource(file.Path))
                {
                    continue;
                }

                // A configuration file states a default a hardened baseline would not ship. In code, a named argument
                // such as httpOnly: false is a call argument, so only the settings that are insecure wherever they
                // appear are read here.
                Regex insecureDefault = IsConfigurationFile(file.Path)
                    ? IsoPracticeMarkers.InsecureConfigurationDefault
                    : IsoPracticeMarkers.InsecureCodeDefault;
                string[] lines = file.Text.Split('\n');
                for (int i = 0; i < lines.Length && reported < MaxFindings; i++)
                {
                    string trimmed = lines[i].Trim();
                    if (trimmed.StartsWith("//", StringComparison.Ordinal)
                        || trimmed.StartsWith("#", StringComparison.Ordinal)
                        || trimmed.StartsWith("*", StringComparison.Ordinal)
                        || trimmed.StartsWith("<!--", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    if (!insecureDefault.IsMatch(lines[i]))
                    {
                        continue;
                    }

                    result.status = ControlStatus.Fail;
                    result.Findings.Add(InFile(
                        file.Path,
                        i + 1,
                        FindingSeverity.High,
                        "An insecure configuration default is enabled, so a hardened baseline is not in place."));
                    reported++;
                }
            }

            if (result.Findings.Count > 0)
            {
                return;
            }

            ScannedFile? configuration = FindConfiguration();
            if (configuration != null)
            {
                Pass(result, "A configuration baseline is committed and carries no insecure default.", configuration.Path, 1);
                return;
            }

            NotApplicable(result, "The checkout declares no configuration file, so configuration management does not apply to its code.");
        }

        /// <summary>
        /// Finds a configuration file or a container build file.
        /// </summary>
        /// <returns>The file, or null.</returns>
        private ScannedFile? FindConfiguration()
        {
            foreach (ScannedFile file in Scan.Files)
            {
                if (IsConfigurationFile(file.Path))
                {
                    return file;
                }
            }

            return null;
        }

        /// <summary>
        /// Tells whether a path is a configuration baseline rather than code, so a configuration key and a named
        /// argument are told apart.
        /// </summary>
        /// <param name="path">The repository relative path.</param>
        /// <returns>True when the path is a configuration file.</returns>
        private static bool IsConfigurationFile(string path)
        {
            if (string.Equals(Path.GetFileName(path), "Dockerfile", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            string extension = Path.GetExtension(path);
            foreach (string candidate in IsoPracticeMarkers.ConfigurationExtensions)
            {
                if (string.Equals(extension, candidate, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>
    /// Fails when a log or print call passes a credential, a secret or a personal identifier, and passes when nothing
    /// leaks into the log.
    /// </summary>
    internal sealed class IsoDataLeakagePreventionCollector : SharedCollector
    {
        /// <summary>
        /// The maximum number of findings one control reports.
        /// </summary>
        private const int MaxFindings = 20;

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public IsoDataLeakagePreventionCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Reports a log call that carries a secret, and otherwise passes or is not applicable without code.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            int reported = 0;
            foreach (ScannedFile file in Scan.CodeFiles())
            {
                if (IsTestSource(file.Path))
                {
                    continue;
                }

                string[] lines = file.Text.Split('\n');
                for (int i = 0; i < lines.Length && reported < MaxFindings; i++)
                {
                    string trimmed = lines[i].Trim();
                    if (trimmed.StartsWith("//", StringComparison.Ordinal)
                        || trimmed.StartsWith("*", StringComparison.Ordinal)
                        || trimmed.StartsWith("#", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    if (!IsoPracticeMarkers.LeaksSecret(lines[i]))
                    {
                        continue;
                    }

                    result.status = ControlStatus.Fail;
                    result.Findings.Add(InFile(
                        file.Path,
                        i + 1,
                        FindingSeverity.High,
                        "A log or print call passes a credential, a secret or a personal identifier, so the value leaves the process in the log."));
                    reported++;
                }
            }

            if (result.Findings.Count > 0)
            {
                return;
            }

            ScannedFile? source = FirstSourceFile();
            if (source == null)
            {
                NotApplicable(result, "The checkout holds no source file, so there is no log call that could leak data.");
                return;
            }

            Pass(result, "No log or print call passes a credential, a secret or a personal identifier.", source.Path, 1);
        }
    }

    /// <summary>
    /// Passes when CI tests every change and a second person reviews it, and fails when either is missing: the two
    /// together are what a secure development life cycle and a change process leave in code.
    /// </summary>
    internal sealed class IsoPipelineAndReviewCollector : SharedCollector
    {
        /// <summary>
        /// The behavior the collector reports, for example whether a change is tested before it lands.
        /// </summary>
        private readonly string subject;

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        /// <param name="subject">The behavior the control expects, for example <c>change</c>.</param>
        public IsoPipelineAndReviewCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition, string subject)
            : base(scan, definition)
        {
            this.subject = subject;
        }

        /// <summary>
        /// Fails without a pipeline or a review requirement, and passes when both exist.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            ScannedFile? pipeline = FindPipeline(out string? trigger, out string? job);
            if (pipeline == null || trigger == null || job == null)
            {
                Fail(result, AtFirstSource(
                    FindingSeverity.High,
                    "No continuous integration pipeline was found, so no " + subject + " is built and tested automatically before it lands."));
                return;
            }

            string? review = FindReview();
            if (review == null)
            {
                Fail(result, InFile(
                    pipeline.Path,
                    Math.Max(1, pipeline.LineOf(trigger)),
                    FindingSeverity.High,
                    "A pipeline tests the " + subject + " ('" + trigger + "' and '" + job + "') but no review requirement (CODEOWNERS or a required review setting) was found, so it can land unread."));
                return;
            }

            Pass(
                result,
                "A pipeline tests every " + subject + " ('" + trigger + "' and '" + job + "') and a review requirement is recorded ('" + review + "').",
                pipeline.Path,
                Math.Max(1, pipeline.LineOf(trigger)));
        }

        /// <summary>
        /// Finds the committed pipeline that runs on a change and tests or builds it.
        /// </summary>
        /// <param name="trigger">The trigger marker found, or null.</param>
        /// <param name="job">The test or build marker found, or null.</param>
        /// <returns>The pipeline file, or null.</returns>
        private ScannedFile? FindPipeline(out string? trigger, out string? job)
        {
            foreach (ScannedFile file in Scan.Files)
            {
                string normalized = file.Path.Replace('\\', '/');
                string name = Path.GetFileName(normalized);
                bool pipeline = normalized.IndexOf(".github/workflows/", StringComparison.OrdinalIgnoreCase) >= 0
                    || string.Equals(name, ".gitlab-ci.yml", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(name, "azure-pipelines.yml", StringComparison.OrdinalIgnoreCase);
                if (!pipeline)
                {
                    continue;
                }

                trigger = FirstTokenIn(file, IsoPracticeMarkers.TriggerTokens);
                job = FirstTokenIn(file, IsoPracticeMarkers.JobTokens);
                if (trigger != null && job != null)
                {
                    return file;
                }
            }

            trigger = null;
            job = null;
            return null;
        }

        /// <summary>
        /// Finds a review requirement, as a code owner file or a review setting.
        /// </summary>
        /// <returns>The marker or file path found, or null.</returns>
        private string? FindReview()
        {
            foreach (string candidate in IsoPracticeMarkers.ReviewFileNames)
            {
                if (Scan.Context.FileExists(candidate))
                {
                    return candidate;
                }
            }

            ScannedFile? review = FirstCodeOrConfigWith(IsoPracticeMarkers.ReviewTokens, out string? token);
            if (token != null)
            {
                return token;
            }
            if (review != null)
            {
                return review.Path;
            }

            // No code owner file, no review setting and no file that mentions a review is a real answer: the checkout
            // records no review requirement, and the caller reports that. null is that answer, not a lost value.
            return null;
        }
    }

    /// <summary>
    /// Passes when the checkout exposes endpoints and validates the input they accept, fails when endpoints exist with
    /// no validation, and does not apply when nothing exposes an endpoint.
    /// </summary>
    internal sealed class IsoSecurityRequirementsCollector : SharedCollector
    {
        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public IsoSecurityRequirementsCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Passes on validation, fails on an endpoint without one, and is not applicable without endpoints.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            ScannedFile? endpoint = FirstCodeOrConfigWith(IsoPracticeMarkers.EndpointTokens, out string? endpointToken);
            if (endpoint == null || endpointToken == null)
            {
                NotApplicable(result, "The checkout exposes no endpoint, so application security requirements do not apply to its code.");
                return;
            }

            ScannedFile? validation = FirstCodeOrConfigWith(IsoPracticeMarkers.ValidationTokens, out string? validationToken);
            if (validation != null && validationToken != null)
            {
                Pass(result, "The application validates the input it accepts ('" + validationToken + "').", validation.Path, validation.LineOf(validationToken));
                return;
            }

            Fail(result, InFile(
                endpoint.Path,
                endpoint.LineOf(endpointToken),
                FindingSeverity.High,
                "An endpoint is exposed but no input validation or application security requirement was found, so the application accepts input it never checked."));
        }
    }

    /// <summary>
    /// Fails on dynamic evaluation, an unsafe HTML sink or a query built by concatenation, and passes when the code uses
    /// none of them.
    /// </summary>
    internal sealed class IsoSecureCodingCollector : SharedCollector
    {
        /// <summary>
        /// The maximum number of findings one control reports.
        /// </summary>
        private const int MaxFindings = 20;

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public IsoSecureCodingCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Reports dangerous coding patterns, and otherwise passes or is not applicable without code.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            int reported = 0;
            foreach (ScannedFile file in Scan.CodeFiles())
            {
                if (IsTestSource(file.Path))
                {
                    continue;
                }

                string[] lines = file.Text.Split('\n');
                for (int i = 0; i < lines.Length && reported < MaxFindings; i++)
                {
                    if (IsoPracticeMarkers.IsCommentLine(lines[i]) || !MatchesDangerousPattern(lines[i]))
                    {
                        continue;
                    }

                    result.status = ControlStatus.Fail;
                    result.Findings.Add(InFile(
                        file.Path,
                        i + 1,
                        FindingSeverity.High,
                        "A dangerous coding pattern is used (dynamic evaluation, an unsafe HTML sink or a query built by concatenation), which secure coding prohibits."));
                    reported++;
                }
            }

            if (result.Findings.Count > 0)
            {
                return;
            }

            ScannedFile? source = FirstSourceFile();
            if (source == null)
            {
                NotApplicable(result, "The checkout holds no source file, so there is no coding practice to check.");
                return;
            }

            Pass(result, "No dynamic evaluation, unsafe HTML sink or string-built query was found.", source.Path, 1);
        }

        /// <summary>
        /// Tells whether a line matches one of the prohibited patterns.
        /// </summary>
        /// <param name="line">The line to read.</param>
        /// <returns>True when the line uses one of them.</returns>
        private static bool MatchesDangerousPattern(string line)
        {
            foreach (Regex pattern in IsoPracticeMarkers.DangerousPatterns)
            {
                if (pattern.IsMatch(line))
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>
    /// Passes when a security scanner runs over the checkout, and fails when no security testing is configured.
    /// </summary>
    internal sealed class IsoSecurityTestingCollector : SharedCollector
    {
        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public IsoSecurityTestingCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Passes on a configured security scanner and fails when none exists.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            ScannedFile? scanner = FirstFileWith(IsoPracticeMarkers.SecurityScannerTokens, out string? token);
            if (scanner != null && token != null)
            {
                Pass(result, "A security scanner runs over the checkout ('" + token + "').", scanner.Path, Math.Max(1, scanner.LineOf(token)));
                return;
            }

            Fail(result, AtFirstSource(
                FindingSeverity.High,
                "No security testing (CodeQL, Semgrep, Snyk, Dependabot or an equivalent scanner) was found, so a known weakness would reach a release untested."));
        }
    }

    /// <summary>
    /// Passes when the checkout exposes endpoints, validates input and uses no dangerous coding pattern, fails when a
    /// practice of the secure development life cycle is missing, and does not apply when the checkout holds no code.
    /// </summary>
    internal sealed class IsoSecureDevelopmentCollector : SharedCollector
    {
        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public IsoSecureDevelopmentCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Reports the missing practice of the secure development life cycle, and passes when all of them are present.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            ScannedFile? source = FirstSourceFile();
            if (source == null)
            {
                NotApplicable(result, "The checkout holds no source file, so there is no secure development process to check.");
                return;
            }

            ScannedFile? scanner = FirstFileWith(IsoPracticeMarkers.SecurityScannerTokens, out string? scannerToken);
            if (scanner == null || scannerToken == null)
            {
                Fail(result, InFile(
                    source.Path,
                    1,
                    FindingSeverity.High,
                    "The secure development life cycle runs no security testing: no security scanner was found in the checkout."));
                return;
            }

            ScannedFile? endpoint = FirstCodeOrConfigWith(IsoPracticeMarkers.EndpointTokens, out string? endpointToken);
            if (endpoint != null && endpointToken != null)
            {
                ScannedFile? validation = FirstCodeOrConfigWith(IsoPracticeMarkers.ValidationTokens, out _);
                if (validation == null)
                {
                    Fail(result, InFile(
                        endpoint.Path,
                        endpoint.LineOf(endpointToken),
                        FindingSeverity.High,
                        "The secure development life cycle sets no application security requirement: an endpoint is exposed but no input validation was found."));
                    return;
                }
            }

            foreach (ScannedFile file in Scan.CodeFiles())
            {
                if (IsTestSource(file.Path))
                {
                    continue;
                }

                string[] lines = file.Text.Split('\n');
                for (int i = 0; i < lines.Length; i++)
                {
                    if (IsoPracticeMarkers.IsCommentLine(lines[i]))
                    {
                        continue;
                    }

                    if (MatchesDangerous(lines[i]))
                    {
                        Fail(result, InFile(
                            file.Path,
                            i + 1,
                            FindingSeverity.High,
                            "The secure development life cycle does not enforce secure coding: a dangerous pattern is used in the source."));
                        return;
                    }
                }
            }

            Pass(result, "The secure development life cycle runs security testing, states its security requirements and enforces secure coding.", scanner.Path, Math.Max(1, scanner.LineOf(scannerToken)));
        }

        /// <summary>
        /// Tells whether a line matches one of the prohibited coding patterns.
        /// </summary>
        /// <param name="line">The line to read.</param>
        /// <returns>True when the line uses one of them.</returns>
        private static bool MatchesDangerous(string line)
        {
            foreach (Regex pattern in IsoPracticeMarkers.DangerousPatterns)
            {
                if (pattern.IsMatch(line))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
