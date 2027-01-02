// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.AuditFindingLimits;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// The markers the ISO/IEC 27001 collectors share, kept in one place so the calendar of checks cannot drift apart.
    /// </summary>
    internal static class IsoPracticeMarkers
    {
        /// <summary>
        /// The insecure defaults that a hardened baseline would not ship, in a configuration file or in code alike:
        /// debug mode on, a detailed error page, any-origin CORS, a skipped certificate check. These name a call or a
        /// setting that is insecure wherever it appears.
        /// </summary>
        private const string InsecureDefaultPattern =
            @"""(?:debug|debugmode)""\s*:\s*true|\bdebug\s*=\s*true|\benabledetailederrors\b|\benabledeveloperexceptionpage\b"
                + @"|\ballowanyorigin\b|\binsecureskipverify\b|\bverifyssl\s*=\s*false";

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
        /// The markers that show the checkout authenticates at all.
        /// </summary>
        public static readonly string[] AuthenticationTokens =
        {
            "addauthentication", "useauthentication", "jwtbearer", "jwt", "oauth", "openidconnect", "passport",
            "signin", "login", "password"
        };

        /// <summary>
        /// The configuration file extensions and names that count as a configuration baseline.
        /// </summary>
        public static readonly string[] ConfigurationExtensions = { ".json", ".yml", ".yaml", ".toml", ".config", ".properties", ".ini", ".conf" };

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
        /// The markers that show the code handles personal or confidential data.
        /// </summary>
        public static readonly string[] DataTokens =
        {
            "email", "phone", "postaladdress", "dateofbirth", "socialsecurity", "ssn", "patient", "diagnosis",
            "medicalrecord", "healthdata", "creditcard", "accountnumber", "fullname"
        };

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
        /// The markers that show an endpoint or route exists.
        /// </summary>
        public static readonly string[] EndpointTokens =
        {
            "[HttpGet", "[HttpPost", "[HttpPut", "[HttpDelete", "MapGet(", "MapPost(", "MapPut(", "MapDelete(",
            "app.get(", "app.post(", "router.get(", "router.post(", "@app.route", "@get(", "@post(", "@requestmapping",
            "httpTrigger", "[route(", "httplistener"
        };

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
        /// Matches an insecure default in code. A named argument such as <c>httpOnly: false</c> is a call argument and
        /// not a configuration default: a CSRF double-submit cookie must stay readable by script, so the cookie flag is
        /// not part of this pattern.
        /// </summary>
        public static readonly Regex InsecureCodeDefault = new Regex(
            InsecureDefaultPattern,
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

        /// <summary>
        /// Matches an insecure default in a configuration file, where <c>"httpOnly": false</c> is a setting a hardened
        /// baseline would not ship.
        /// </summary>
        public static readonly Regex InsecureConfigurationDefault = new Regex(
            InsecureDefaultPattern + @"|\bhttponly\b""?\s*:\s*false",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

        /// <summary>
        /// The markers that show the pipeline runs a test or a build.
        /// </summary>
        public static readonly string[] JobTokens = { "test", "build", "dotnet", "npm", "pytest", "mvn", "gradle" };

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

        /// <summary>
        /// Matches a stored credential compared as plain text instead of through a key derivation function.
        /// </summary>
        public static readonly Regex PlaintextCredentialComparison = new Regex(
            @"\b(?:password|passwd|pwd|secret)\b\s*(?:==|===|!=|!==)\s*(?!null\b|true\b|false\b)[A-Za-z_][\w.]*",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

        /// <summary>
        /// The markers that show a privileged route, which needs a role or policy guard.
        /// </summary>
        public static readonly string[] PrivilegedRouteTokens = { "/admin", "admin/", "/root", "/superuser", "/internal/" };

        /// <summary>
        /// The code owner files that require a second person's review of a change.
        /// </summary>
        public static readonly string[] ReviewFileNames =
        {
            ".github/CODEOWNERS", ".github/codeowners", "CODEOWNERS", "docs/CODEOWNERS"
        };

        /// <summary>
        /// The markers that show a change needs a second person's review.
        /// </summary>
        public static readonly string[] ReviewTokens =
        {
            "required_pull_request_reviews", "required_approving_review_count", "required_reviewers",
            "required reviewers", "review required", "codeowners"
        };

        /// <summary>
        /// Matches a secret or credential word that is passed as an argument, so the word is followed by an argument
        /// separator. The call that receives it is found by walking outwards through the parentheses, so a log call that
        /// sits inside a condition, a lambda or another call is judged by its own argument list.
        /// </summary>
        public static readonly Regex SecretArgument = new Regex(
            @"\b(?<secret>password|passwd|secret|apikey|accesstoken|refreshtoken|privatekey|ssn|creditcard|cardnumber)\s*[,)]",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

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
        /// The markers that show strong authentication: a key derivation function, PKCE or a second factor.
        /// </summary>
        public static readonly string[] StrongAuthenticationTokens =
        {
            "code_challenge", "code_verifier", "pkce", "mfa", "totp", "webauthn", "argon2", "bcrypt", "pbkdf2", "scrypt",
            "passwordhash", "verifyhashedpassword", "hash_equals", "hashpassword"
        };

        /// <summary>
        /// The markers that show a pipeline tests or builds every change.
        /// </summary>
        public static readonly string[] TriggerTokens = { "pull_request", "merge_request", "on: push", "push:" };

        /// <summary>
        /// The markers that show input is validated against an explicit requirement.
        /// </summary>
        public static readonly string[] ValidationTokens =
        {
            "validate(", "isvalid", "validator", "modelstate", "sanitiz", "escape(", "schema validation", "zod",
            "joi.", "pydantic"
        };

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
            IReadOnlyList<Match> arguments = new List<Match>(SecretArgument.ReadMatches(code));
            if (arguments.Count == 0)
            {
                return false;
            }

            int parametersEnd = -1;
            Match declaration = DeclarationPattern.CheckedMatch(code);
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

        private static bool HasPrefix(string line, int i, char marker, char other)
        {
            return (i > 0 && line[i - 1] == marker)
                || (i > 1 && line[i - 1] == other && line[i - 2] == marker);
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

        private static int ReadHole(string line, int i, StringBuilder kept)
        {
            if (i + 1 < line.Length && line[i + 1] == '{')
            {
                return i + 2;
            }

            int holeEnd = ClosingBrace(line, i);
            kept.Append('(');
            int holeLength = holeEnd - i - 1;
            if (holeLength > 0)
            {
                kept.Append(line, i + 1, holeLength);
            }

            kept.Append(')');
            return holeEnd + 1;
        }

        private static int ReadLiteral(string line, int i, StringBuilder kept)
        {
            bool verbatim = HasPrefix(line, i, '@', '$');
            bool interpolated = HasPrefix(line, i, '$', '@');

            kept.Append('"');
            i++;
            while (i < line.Length)
            {
                char c = line[i];
                if (!verbatim && c == '\\')
                {
                    i += 2;
                    continue;
                }
                if (c == '"')
                {
                    if (verbatim && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        i += 2;
                        continue;
                    }
                    return i + 1;
                }
                i = interpolated && c == '{' ? ReadHole(line, i, kept) : i + 1;
            }
            return i;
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

                i = ReadLiteral(line, i, kept);
            }

            return kept.ToString();
        }
    }
}
