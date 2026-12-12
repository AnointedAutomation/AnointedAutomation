// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// The base of every shared evidence collector: it owns the scan, stamps the catalog title on the result and offers
    /// the little helpers each control repeats.
    /// </summary>
    internal abstract class SharedCollector : IComplianceCollector
    {
        /// <summary>
        /// Creates a collector over one shared scan.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition of the control.</param>
        protected SharedCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
        {
            Scan = scan;
            Definition = definition;
        }

        /// <summary>
        /// The checkout scan.
        /// </summary>
        protected SharedEvidenceScan Scan { get; }

        /// <summary>
        /// The catalog definition of the control.
        /// </summary>
        protected FrameworkControlDefinition Definition { get; }

        /// <summary>
        /// The stable id of the control, which is also its rule id.
        /// </summary>
        public string ControlId => Definition.Id;

        /// <summary>
        /// Runs the control over the checkout.
        /// </summary>
        /// <param name="context">The checkout to inspect.</param>
        /// <returns>The control result, with its id and catalog title already set.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> is null.</exception>
        public ControlResult Collect(CollectorContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            ControlResult result = new ControlResult
            {
                ControlId = ControlId,
                Title = Definition.Title
            };

            CollectCore(result);
            return result;
        }

        /// <summary>
        /// Fills the result the collector was given.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected abstract void CollectCore(ControlResult result);

        /// <summary>
        /// Builds a finding at the first source or configuration file that carries a token, or with no location when no
        /// file does.
        /// </summary>
        /// <param name="severity">The severity.</param>
        /// <param name="message">What is wrong.</param>
        /// <param name="token">The token to locate, or null.</param>
        /// <returns>The finding.</returns>
        protected Finding At(FindingSeverity severity, string message, string? token = null)
        {
            return Scan.FindingAt(ControlId, severity, message, Definition.Remediation, token);
        }

        /// <summary>
        /// Builds a finding at a known file and line.
        /// </summary>
        /// <param name="filePath">The repository relative path of the file.</param>
        /// <param name="line">The one based line, or 0 for the whole file.</param>
        /// <param name="severity">The severity.</param>
        /// <param name="message">What is wrong.</param>
        /// <returns>The finding.</returns>
        protected Finding InFile(string filePath, int line, FindingSeverity severity, string message)
        {
            return new Finding
            {
                RuleId = ControlId,
                severity = severity,
                Message = message,
                Remediation = Definition.Remediation,
                FilePath = filePath,
                line = line
            };
        }

        /// <summary>
        /// The directory names that hold test harnesses rather than product source.
        /// </summary>
        private static readonly string[] TestDirectoryNames = { "test", "tests", "testdata", "__tests__", "spec", "specs" };

        /// <summary>
        /// Tells whether a path holds test code, which is a harness rather than product behaviour: a test that asserts a
        /// throw should never have to write the product log, and a test fixture may write the very pattern the check
        /// prohibits. A directory named for tests, or a project whose name ends in <c>.Tests</c>, is one.
        /// </summary>
        /// <param name="path">The repository relative path.</param>
        /// <returns>True when the path is test code.</returns>
        protected static bool IsTestSource(string path)
        {
            string[] segments = path.Split('/');
            for (int i = 0; i < segments.Length - 1; i++)
            {
                string name = segments[i].ToLowerInvariant();
                foreach (string test in TestDirectoryNames)
                {
                    if (name == test)
                    {
                        return true;
                    }
                }

                if (name.EndsWith(".tests", StringComparison.Ordinal) || name.EndsWith(".test", StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Finds the first source or configuration file that contains one of the tokens.
        /// </summary>
        /// <param name="tokens">The tokens to look for.</param>
        /// <param name="token">The token found in the file, or null.</param>
        /// <returns>The file, or null when no source or configuration file contains a token.</returns>
        protected ScannedFile? FirstCodeOrConfigWith(string[] tokens, out string? token)
        {
            foreach (ScannedFile file in Scan.CodeOrConfigFiles())
            {
                token = FirstTokenIn(file, tokens);
                if (token != null)
                {
                    return file;
                }
            }

            token = null;
            return null;
        }

        /// <summary>
        /// Finds the first source or configuration file outside a test harness that contains a token, so a fixture or a
        /// test helper never stands in for product behaviour.
        /// </summary>
        /// <param name="token">The token to look for.</param>
        /// <returns>The file, or null when no such file contains the token.</returns>
        protected ScannedFile? FirstNonTestCodeOrConfigContaining(string token)
        {
            foreach (ScannedFile file in Scan.CodeOrConfigFiles())
            {
                if (IsTestSource(file.Path))
                {
                    continue;
                }

                if (file.Contains(token))
                {
                    return file;
                }
            }

            return null;
        }

        /// <summary>
        /// Finds the first source or configuration file that is not a test harness and contains one of the tokens, so a
        /// fixture or a test helper never stands in for product behaviour.
        /// </summary>
        /// <param name="tokens">The tokens to look for.</param>
        /// <param name="token">The token found in the file, or null.</param>
        /// <returns>The file, or null when no such file contains a token.</returns>
        protected ScannedFile? FirstNonTestCodeOrConfigWith(string[] tokens, out string? token)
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

        /// <summary>
        /// Finds the first file of any kind that contains one of the tokens.
        /// </summary>
        /// <param name="tokens">The tokens to look for.</param>
        /// <param name="token">The token found in the file, or null.</param>
        /// <returns>The file, or null when no file contains a token.</returns>
        protected ScannedFile? FirstFileWith(string[] tokens, out string? token)
        {
            foreach (ScannedFile file in Scan.Files)
            {
                token = FirstTokenIn(file, tokens);
                if (token != null)
                {
                    return file;
                }
            }

            token = null;
            return null;
        }

        /// <summary>
        /// Finds the first token a file contains, ignoring case.
        /// </summary>
        /// <param name="file">The file to search.</param>
        /// <param name="tokens">The tokens to look for.</param>
        /// <returns>The token, or null when none occurs.</returns>
        protected static string? FirstTokenIn(ScannedFile file, string[] tokens)
        {
            foreach (string token in tokens)
            {
                if (file.Contains(token))
                {
                    return token;
                }
            }

            return null;
        }

        /// <summary>
        /// Finds the first source file, so a missing control still points at the code that should provide it.
        /// </summary>
        /// <returns>The file, or null when the checkout holds no source file.</returns>
        protected ScannedFile? FirstSourceFile()
        {
            foreach (ScannedFile file in Scan.CodeFiles())
            {
                return file;
            }

            return null;
        }

        /// <summary>
        /// Builds a finding at the first source file, or with no location when the checkout holds no source file.
        /// </summary>
        /// <param name="severity">The severity.</param>
        /// <param name="message">What is wrong.</param>
        /// <returns>The finding.</returns>
        protected Finding AtFirstSource(FindingSeverity severity, string message)
        {
            ScannedFile? file = FirstSourceFile();
            if (file == null)
            {
                return At(severity, message);
            }

            return InFile(file.Path, 1, severity, message);
        }

        /// <summary>
        /// Marks a control as passing and records what proves it.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        /// <param name="description">What the evidence shows.</param>
        protected void Pass(ControlResult result, string description)
        {
            result.status = ControlStatus.Pass;
            result.Evidence.Add(new EvidenceItem
            {
                Kind = "scan",
                Description = description,
                FilePath = null,
                line = 0
            });
        }

        /// <summary>
        /// Marks a control as passing and records the file that proves it.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        /// <param name="description">What the evidence shows.</param>
        /// <param name="filePath">The repository relative path of the file.</param>
        /// <param name="line">The one based line, or 0 for the whole file.</param>
        protected void Pass(ControlResult result, string description, string filePath, int line)
        {
            result.status = ControlStatus.Pass;
            result.Evidence.Add(new EvidenceItem
            {
                Kind = "source",
                Description = description,
                FilePath = filePath,
                line = line
            });
        }

        /// <summary>
        /// Marks a control as failing with one finding.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        /// <param name="finding">The finding that explains the failure.</param>
        protected void Fail(ControlResult result, Finding finding)
        {
            result.status = ControlStatus.Fail;
            result.Findings.Add(finding);
        }

        /// <summary>
        /// Marks a control as partially meeting the requirement with one finding.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        /// <param name="finding">The finding that explains the gap.</param>
        protected void Partial(ControlResult result, Finding finding)
        {
            result.status = ControlStatus.Partial;
            result.Findings.Add(finding);
        }

        /// <summary>
        /// Marks a control as needing a document or attestation a person must supply, and records why.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        /// <param name="reason">What the checkout did or did not show.</param>
        /// <param name="checklist">What a person must supply.</param>
        protected void NeedsHuman(ControlResult result, string reason, params string[] checklist)
        {
            result.status = ControlStatus.NeedsHumanEvidence;
            result.Evidence.Add(new EvidenceItem
            {
                Kind = "scan",
                Description = reason,
                FilePath = null,
                line = 0
            });

            foreach (string item in checklist)
            {
                result.HumanEvidenceChecklist.Add(item);
            }
        }

        /// <summary>
        /// Marks a control as not applying to this checkout and records why.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        /// <param name="reason">Why the control does not apply.</param>
        protected void NotApplicable(ControlResult result, string reason)
        {
            result.status = ControlStatus.NotApplicable;
            result.Evidence.Add(new EvidenceItem
            {
                Kind = "scan",
                Description = reason,
                FilePath = null,
                line = 0
            });
        }
    }

    /// <summary>
    /// Fails when source or configuration carries what looks like a hardcoded credential. The value is never echoed in
    /// the finding, so the report itself cannot leak the secret.
    /// </summary>
    internal sealed class SharedCredentialCollector : SharedCollector
    {
        /// <summary>
        /// The maximum number of findings one control reports.
        /// </summary>
        private const int MaxFindings = 25;

        /// <summary>
        /// Matches a credential-shaped assignment.
        /// </summary>
        private static readonly Regex CredentialPattern = new Regex(
            @"(password|passwd|pwd|secret|api[_-]?key|apikey|access[_-]?token|auth[_-]?token|client[_-]?secret|private[_-]?key)[""']?\s*[:=]\s*[""'](?<value>[^""'\r\n]{8,})[""']",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        /// <summary>
        /// The patterns a whole value must match to be a placeholder or a reference, not a secret. Each is anchored, so a
        /// real secret that merely contains a word such as "sample" or a "$" is still reported.
        /// </summary>
        private static readonly Regex[] SafeValuePatterns =
        {
            new Regex(@"^\$\{?[A-Za-z_][\w.:-]*\}?$", RegexOptions.CultureInvariant),
            new Regex(@"^\$\([^)]*\)$", RegexOptions.CultureInvariant),
            new Regex(@"^\{\{[^{}]*\}\}$", RegexOptions.CultureInvariant),
            new Regex(@"^\{[^{}]*\}$", RegexOptions.CultureInvariant),
            new Regex(@"^<[^<>]*>$", RegexOptions.CultureInvariant),
            new Regex(@"^%[^%]+%$", RegexOptions.CultureInvariant),
            new Regex(@"^(process\.env|os\.environ|System\.Environment|Environment\.GetEnvironmentVariable|getenv|env)\b", RegexOptions.CultureInvariant),
            new Regex(@"^[x*]+$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant),
            new Regex(@"^(changeme|change[-_ ]me|example|placeholder|todo|redacted|none|null|dummy|sample|test-only)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant),
            new Regex(@"^(your|replace|example|sample|dummy|placeholder|test-only)[-_ ][A-Za-z0-9_ -]*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)
        };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public SharedCredentialCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Reports every credential-shaped literal that is not a placeholder or an environment reference, in product
        /// source only: a test fixture may carry the very literal the check prohibits.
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

                    Match match = CredentialPattern.Match(lines[i]);
                    if (!match.Success || IsSafe(match.Groups["value"].Value))
                    {
                        continue;
                    }

                    result.status = ControlStatus.Fail;
                    result.Findings.Add(InFile(
                        file.Path,
                        i + 1,
                        FindingSeverity.Critical,
                        "The line assigns what looks like a credential literal; the value is not repeated here. Read it from a secret store or an environment variable instead."));
                    reported++;
                }
            }

            if (result.Findings.Count == 0)
            {
                Pass(result, "No hardcoded credential was found in source or configuration.");
            }
        }

        /// <summary>
        /// Tells whether the whole matched value is a placeholder or an environment reference.
        /// </summary>
        /// <param name="value">The matched value.</param>
        /// <returns>True when the value is not a real secret.</returns>
        private static bool IsSafe(string value)
        {
            foreach (Regex pattern in SafeValuePatterns)
            {
                if (pattern.IsMatch(value))
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>
    /// Passes when the checkout encrypts its data stores at rest, fails when a store is configured without any
    /// encryption setting, and does not apply when the checkout stores no data locally.
    /// </summary>
    internal sealed class SharedEncryptionAtRestCollector : SharedCollector
    {
        /// <summary>
        /// The markers that prove encryption at rest is configured.
        /// </summary>
        private static readonly string[] EncryptionTokens =
        {
            "encryption", "encrypted", "encrypt(", "encrypting", "aes", "kms", "transparentdataencryption", "tde",
            "serversideencryption", "diskencryption", "at rest", "envelopeencryption"
        };

        /// <summary>
        /// The markers that show the checkout owns a data store.
        /// </summary>
        private static readonly string[] StoreTokens =
        {
            "dbcontext", "sqlconnection", "npgsql", "mongoclient", "mongoose", "sqlalchemy", "jdbc", "entityframework",
            "bucket", "blobcontainer", "connectionstring", "postgres", "mysql", "mongodb", "redis", "elasticsearch",
            "dynamodb", "firestore", "bigquery", "snowflake", "parquet", "sqlite"
        };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public SharedEncryptionAtRestCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Passes on an encryption setting, fails on a data store with none, and is not applicable otherwise.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            foreach (string token in EncryptionTokens)
            {
                ScannedFile? file = Scan.FirstCodeOrConfigContaining(token);
                if (file != null)
                {
                    Pass(result, "An encryption-at-rest setting was found ('" + token + "').", file.Path, file.LineOf(token));
                    return;
                }
            }

            foreach (string token in StoreTokens)
            {
                ScannedFile? file = Scan.FirstCodeOrConfigContaining(token);
                if (file != null)
                {
                    Fail(result, InFile(
                        file.Path,
                        file.LineOf(token),
                        FindingSeverity.High,
                        "A data store is configured ('" + token + "') but no encryption-at-rest setting was found in the checkout."));
                    return;
                }
            }

            NotApplicable(result, "The checkout configures no data store, so encryption at rest does not apply to its code.");
        }
    }

    /// <summary>
    /// Fails on plaintext http endpoints, passes when TLS is enforced, and does not apply when the checkout makes no
    /// network call.
    /// </summary>
    internal sealed class SharedEncryptionInTransitCollector : SharedCollector
    {
        /// <summary>
        /// The maximum number of insecure endpoints one control reports.
        /// </summary>
        private const int MaxFindings = 10;

        /// <summary>
        /// The URL fragments that are not a service call, so a plaintext schema or documentation link is not reported.
        /// </summary>
        private static readonly string[] InsecureExemptions =
        {
            "localhost", "127.0.0.1", "[::1]", "0.0.0.0", "schemas.", "xmlns", "w3.org", "example.com", "example.org",
            "json-schema.org", "opensource.org", "apache.org", "gnu.org", "creativecommons.org", "schema.org",
            "purl.org", "maven.apache.org", "dotnet.microsoft.com"
        };

        /// <summary>
        /// The markers that prove TLS is enforced or used.
        /// </summary>
        private static readonly string[] TlsTokens =
        {
            "https://", "useredirection", "usehttpsredirection", "requirehttps", "sslmode", "ssl=true", "tls",
            "certificate", "httpsredirection", "hsts"
        };

        /// <summary>
        /// The markers that show the checkout makes network calls.
        /// </summary>
        private static readonly string[] NetworkTokens =
        {
            "httpclient", "fetch(", "axios", "requests.", "webclient", "urllib", "grpc", "okhttp", "resttemplate",
            "socket", "http://", "https://"
        };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public SharedEncryptionInTransitCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Reports plaintext endpoints in product source only, passes on TLS evidence and is not applicable without
        /// network calls: a test that calls a local stub over http is not a product endpoint.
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

                string[] lines = file.Text.Split('\n');
                for (int i = 0; i < lines.Length && reported < MaxFindings; i++)
                {
                    int index = lines[i].IndexOf("http://", StringComparison.OrdinalIgnoreCase);
                    if (index < 0 || IsExempt(lines[i]))
                    {
                        continue;
                    }

                    result.status = ControlStatus.Fail;
                    result.Findings.Add(InFile(
                        file.Path,
                        i + 1,
                        FindingSeverity.High,
                        "A plaintext http endpoint is configured; data in transit can be read or changed on the path."));
                    reported++;
                }
            }

            if (result.Findings.Count > 0)
            {
                return;
            }

            foreach (string token in TlsTokens)
            {
                ScannedFile? file = FirstNonTestCodeOrConfigContaining(token);
                if (file != null)
                {
                    Pass(result, "TLS is enforced or used ('" + token + "').", file.Path, file.LineOf(token));
                    return;
                }
            }

            foreach (string token in NetworkTokens)
            {
                ScannedFile? file = FirstNonTestCodeOrConfigContaining(token);
                if (file != null)
                {
                    Fail(result, InFile(
                        file.Path,
                        file.LineOf(token),
                        FindingSeverity.High,
                        "The checkout makes network calls but no TLS enforcement or HTTPS use was found."));
                    return;
                }
            }

            NotApplicable(result, "The checkout makes no network call, so encryption in transit does not apply to its code.");
        }

        /// <summary>
        /// Tells whether a line with a plaintext URL is a schema, a documentation link or a local address.
        /// </summary>
        /// <param name="line">The line to check.</param>
        /// <returns>True when the line is exempt.</returns>
        private static bool IsExempt(string line)
        {
            foreach (string marker in InsecureExemptions)
            {
                if (line.IndexOf(marker, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>
    /// Passes when the checkout authenticates and authorizes its endpoints, fails when endpoints exist without an access
    /// control, and does not apply when there is nothing to protect.
    /// </summary>
    internal sealed class SharedAccessControlCollector : SharedCollector
    {
        /// <summary>
        /// The markers that show an endpoint or route exists.
        /// </summary>
        private static readonly string[] EndpointTokens =
        {
            "[HttpGet", "[HttpPost", "[HttpPut", "[HttpDelete", "MapGet(", "MapPost(", "MapPut(", "MapDelete(",
            "app.get(", "app.post(", "router.get(", "router.post(", "@app.route", "@get(", "@post(", "@requestmapping",
            "httpTrigger", "[route(", "httplistener"
        };

        /// <summary>
        /// The markers that show an authentication or authorization control exists.
        /// </summary>
        private static readonly string[] AuthTokens =
        {
            "[authorize", "addauthentication", "addauthorization", "requireauthenticateduser", "useauthentication",
            "useauthorization", "authenticationmiddleware", "jwt", "oauth", "openidconnect", "passport", "@login_required",
            "isauthenticated", "verifytoken", "requirerole", "requirepermission", "authguard", "authorizationheader"
        };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public SharedAccessControlCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Passes on an access control, fails on an unguarded endpoint and is not applicable without endpoints.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            ScannedFile? endpoint = null;
            string? endpointToken = null;
            foreach (string token in EndpointTokens)
            {
                endpoint = Scan.FirstCodeOrConfigContaining(token);
                if (endpoint != null)
                {
                    endpointToken = token;
                    break;
                }
            }

            if (endpoint == null || endpointToken == null)
            {
                NotApplicable(result, "The checkout exposes no endpoint or route, so access control does not apply to its code.");
                return;
            }

            foreach (string token in AuthTokens)
            {
                ScannedFile? file = Scan.FirstCodeOrConfigContaining(token);
                if (file != null)
                {
                    Pass(result, "An authentication or authorization control was found ('" + token + "').", file.Path, file.LineOf(token));
                    return;
                }
            }

            Fail(result, InFile(
                endpoint.Path,
                endpoint.LineOf(endpointToken),
                FindingSeverity.Critical,
                "An endpoint is exposed but no authentication or authorization control was found in the checkout."));
        }
    }

    /// <summary>
    /// Passes when security-relevant events reach an audit log, and fails when the code keeps no audit trail.
    /// </summary>
    internal sealed class SharedAuditLoggingCollector : SharedCollector
    {
        /// <summary>
        /// The markers that show an audit trail exists.
        /// </summary>
        private static readonly string[] AuditTokens = { "audit", "securityevent", "security_event", "audittrail" };

        /// <summary>
        /// The markers that show the audit trail is written.
        /// </summary>
        private static readonly string[] WriteTokens =
        {
            "log", "write", "record", "emit", "info", "warn", "error", "trace", "print", "persist", "insert", "save"
        };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public SharedAuditLoggingCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Passes when an audit marker and a write marker meet in one source file, and fails otherwise.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            foreach (ScannedFile file in Scan.CodeFiles())
            {
                string? auditToken = FirstPresent(file, AuditTokens);
                if (auditToken == null)
                {
                    continue;
                }

                string? writeToken = FirstPresent(file, WriteTokens);
                if (writeToken == null)
                {
                    continue;
                }

                Pass(
                    result,
                    "The code writes security-relevant events to an audit trail ('" + auditToken + "' and '" + writeToken + "').",
                    file.Path,
                    file.LineOf(auditToken));
                return;
            }

            const string Message = "No source file records security-relevant events in an audit log, so access and change events cannot be reviewed.";
            ScannedFile? context = FirstSourceFile();
            if (context == null)
            {
                Fail(result, At(FindingSeverity.High, Message));
                return;
            }

            int line = context.LineOfAny("email", "patient", "record", "account", "user");
            Fail(result, InFile(context.Path, line == 0 ? 1 : line, FindingSeverity.High, Message));
        }

        /// <summary>
        /// Finds the first token a file contains.
        /// </summary>
        /// <param name="file">The file to search.</param>
        /// <param name="tokens">The tokens to look for.</param>
        /// <returns>The token, or null when none occurs.</returns>
        private static string? FirstPresent(ScannedFile file, string[] tokens)
        {
            foreach (string token in tokens)
            {
                if (file.Contains(token))
                {
                    return token;
                }
            }

            return null;
        }
    }

    /// <summary>
    /// Passes when a scheduled job deletes data at the end of its retention period, reports Partial when the deletion
    /// exists without a schedule, and fails when nothing deletes it.
    /// </summary>
    internal sealed class SharedRetentionDeletionCollector : SharedCollector
    {
        /// <summary>
        /// The words that show data is removed.
        /// </summary>
        private static readonly string[] DeletionTokens = { "delete", "purge", "erase", "anonymi", "remove" };

        /// <summary>
        /// The words that show the removal runs on a schedule.
        /// </summary>
        private static readonly string[] ScheduleTokens = { "cron", "schedule", "backgroundservice", "ihostedservice", "timer", "quartz", "hangfire", "jobscheduler" };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public SharedRetentionDeletionCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Reports a missing retention job, an unscheduled one, or a passing scheduled one.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            ScannedFile? job = FindRetentionJob();
            if (job == null)
            {
                Fail(result, At(
                    FindingSeverity.High,
                    "No source file deletes or anonymises data when its retention period ends."));
                return;
            }

            int line = job.LineOf("retention");
            if (line == 0)
            {
                line = job.LineOfAny(DeletionTokens);
            }

            bool scheduled = false;
            foreach (string token in ScheduleTokens)
            {
                if (job.Contains(token))
                {
                    scheduled = true;
                    break;
                }
            }

            if (!scheduled)
            {
                Partial(result, InFile(
                    job.Path,
                    line,
                    FindingSeverity.Medium,
                    "Retention deletion exists but no scheduled trigger was found, so it runs only when something calls it."));
                return;
            }

            Pass(result, "A scheduled job deletes data when its retention period ends.", job.Path, line);
        }

        /// <summary>
        /// Finds the first source file that deletes data by retention.
        /// </summary>
        /// <returns>The file, or null when none was found.</returns>
        private ScannedFile? FindRetentionJob()
        {
            foreach (ScannedFile file in Scan.CodeFiles())
            {
                if (!file.Contains("retention") && !file.Contains("retain"))
                {
                    continue;
                }

                foreach (string token in DeletionTokens)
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
    /// Passes when the checkout contains a backup mechanism, and otherwise asks a person for the backup policy and the
    /// restore test, because managed backups often live outside the repository and code cannot prove them.
    /// </summary>
    internal sealed class SharedBackupCollector : SharedCollector
    {
        /// <summary>
        /// The markers that show a backup mechanism exists.
        /// </summary>
        private static readonly string[] BackupTokens =
        {
            "backup", "pg_dump", "mysqldump", "mongodump", "snapshot", "restore", "wal-g", "barman", "azure backup",
            "aws backup", "velero"
        };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public SharedBackupCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Passes on a backup mechanism and otherwise asks for human evidence.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            foreach (string token in BackupTokens)
            {
                ScannedFile? file = Scan.FirstFileContaining(token);
                if (file != null)
                {
                    Pass(result, "A backup mechanism was found ('" + token + "').", file.Path, file.LineOf(token));
                    return;
                }
            }

            NeedsHuman(
                result,
                "No backup configuration was found in the checkout, and managed backups often live outside it, so code cannot prove them.",
                "Attach the backup policy, schedule and scope, naming what data and configuration is covered.",
                "Attach the retention of the backups and where the copies are stored.",
                "Attach the most recent successful restore test and what it proved.");
        }
    }

    /// <summary>
    /// Fails on a dependency the local advisory data flags or when no dependency scanner is configured, passes when the
    /// manifests are clear and a scanner runs, and does not apply when the checkout has no dependency manifest.
    /// </summary>
    internal sealed class SharedDependencyVulnerabilityCollector : SharedCollector
    {
        /// <summary>
        /// The maximum number of findings one control reports.
        /// </summary>
        private const int MaxFindings = 25;

        /// <summary>
        /// Matches a package.json dependency entry.
        /// </summary>
        private static readonly Regex JsonDependency = new Regex(
            @"""(?<name>[A-Za-z0-9_.@/\-]+)""\s*:\s*""(?<version>[\^~>=< ]*[0-9][^""]*)""",
            RegexOptions.CultureInvariant);

        /// <summary>
        /// Matches an Include attribute in a package file.
        /// </summary>
        private static readonly Regex IncludeAttribute = new Regex(@"Include=""(?<value>[^""]+)""", RegexOptions.CultureInvariant);

        /// <summary>
        /// Matches a Version attribute in a package file.
        /// </summary>
        private static readonly Regex VersionAttribute = new Regex(@"Version=""(?<value>[^""]+)""", RegexOptions.CultureInvariant);

        /// <summary>
        /// Matches the first numeric version in a range expression.
        /// </summary>
        private static readonly Regex VersionNumber = new Regex(@"(?<value>\d+(\.\d+){0,3})", RegexOptions.CultureInvariant);

        /// <summary>
        /// The markers that show a dependency scanner is configured.
        /// </summary>
        private static readonly string[] ScannerTokens =
        {
            "npm audit", "dotnet list package --vulnerable", "osv-scanner", "trivy", "snyk", "safety", "pip-audit",
            "composer audit", "bundle audit", "govulncheck", "dependabot", "renovate", "cargo audit", "nuget audit"
        };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public SharedDependencyVulnerabilityCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Reports vulnerable ranges, then a missing scanner, and passes when both checks are clear.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            List<ScannedFile> manifests = FindManifests();
            if (manifests.Count == 0)
            {
                NotApplicable(result, "The checkout holds no dependency manifest, so there is no dependency surface to scan.");
                return;
            }

            foreach (ScannedFile manifest in manifests)
            {
                foreach (DependencyUse use in ReadDependencies(manifest))
                {
                    foreach (DependencyAdvisory advisory in DependencyAdvisories.All)
                    {
                        if (result.Findings.Count >= MaxFindings)
                        {
                            break;
                        }

                        if (!string.Equals(advisory.Package, use.Package, StringComparison.OrdinalIgnoreCase)
                            || !IsBelow(use.Version, advisory.Below))
                        {
                            continue;
                        }

                        result.status = ControlStatus.Fail;
                        result.Findings.Add(InFile(
                            manifest.Path,
                            use.line,
                            ParseSeverity(advisory.Severity),
                            "The dependency '" + use.Package + "' " + use.Version + " is below the fixed version "
                                + advisory.Below + " (" + advisory.Id + ": " + advisory.Summary + ")"));
                    }
                }
            }

            if (result.Findings.Count > 0)
            {
                return;
            }

            ScannedFile? scanner = FindScanner();
            if (scanner == null)
            {
                Fail(result, InFile(
                    manifests[0].Path,
                    FirstDependencyLine(manifests[0]),
                    FindingSeverity.High,
                    "The checkout pins dependencies but no dependency scanner (Dependabot, Renovate, npm audit, dotnet list package --vulnerable, osv-scanner, Snyk or Trivy) was found."));
                return;
            }

            Pass(
                result,
                "No dependency is below a locally known fixed version, and a dependency scanner is configured.",
                scanner.Path,
                scanner.LineOfAny(ScannerTokens));
        }

        /// <summary>
        /// Lists the dependency manifests in the checkout.
        /// </summary>
        /// <returns>The manifests.</returns>
        private List<ScannedFile> FindManifests()
        {
            List<ScannedFile> manifests = new List<ScannedFile>();
            foreach (ScannedFile file in Scan.Files)
            {
                string name = System.IO.Path.GetFileName(file.Path);
                if (string.Equals(name, "package.json", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(name, "Directory.Packages.props", StringComparison.OrdinalIgnoreCase)
                    || file.Path.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
                {
                    manifests.Add(file);
                }
            }

            return manifests;
        }

        /// <summary>
        /// Finds a configured dependency scanner.
        /// </summary>
        /// <returns>The file that configures one, or null.</returns>
        private ScannedFile? FindScanner()
        {
            foreach (ScannedFile file in Scan.Files)
            {
                string name = System.IO.Path.GetFileName(file.Path);
                if (string.Equals(name, "dependabot.yml", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(name, "dependabot.yaml", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(name, "renovate.json", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(name, ".snyk", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(name, "osv-scanner.toml", StringComparison.OrdinalIgnoreCase))
                {
                    return file;
                }

                foreach (string token in ScannerTokens)
                {
                    if (file.Contains(token))
                    {
                        return file;
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// Reads the packages and versions declared by one manifest.
        /// </summary>
        /// <param name="manifest">The manifest to read.</param>
        /// <returns>The declared dependencies.</returns>
        private static List<DependencyUse> ReadDependencies(ScannedFile manifest)
        {
            List<DependencyUse> uses = new List<DependencyUse>();
            string[] lines = manifest.Text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (line.TrimStart().StartsWith("//", StringComparison.Ordinal))
                {
                    continue;
                }

                if (System.IO.Path.GetFileName(manifest.Path).Equals("package.json", StringComparison.OrdinalIgnoreCase))
                {
                    foreach (Match match in JsonDependency.Matches(line))
                    {
                        uses.Add(new DependencyUse(match.Groups["name"].Value, match.Groups["version"].Value, i + 1));
                    }

                    continue;
                }

                if (line.IndexOf("<PackageReference", StringComparison.OrdinalIgnoreCase) < 0
                    && line.IndexOf("<PackageVersion", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                Match name = IncludeAttribute.Match(line);
                Match version = VersionAttribute.Match(line);
                if (name.Success && version.Success)
                {
                    uses.Add(new DependencyUse(name.Groups["value"].Value, version.Groups["value"].Value, i + 1));
                }
            }

            return uses;
        }

        /// <summary>
        /// Finds the line of the first dependency declaration in a manifest.
        /// </summary>
        /// <param name="manifest">The manifest.</param>
        /// <returns>The one based line, or 0 when none was found.</returns>
        private static int FirstDependencyLine(ScannedFile manifest)
        {
            List<DependencyUse> uses = ReadDependencies(manifest);
            return uses.Count == 0 ? 0 : uses[0].line;
        }

        /// <summary>
        /// Tells whether a declared version is below a fixed version.
        /// </summary>
        /// <param name="actual">The declared version or range.</param>
        /// <param name="below">The first fixed version.</param>
        /// <returns>True when the lower bound of the declared version is below the fixed version.</returns>
        private static bool IsBelow(string actual, string below)
        {
            Version? declared = ParseVersion(actual);
            Version? fixedVersion = ParseVersion(below);
            if (declared == null || fixedVersion == null)
            {
                return false;
            }

            return declared < fixedVersion;
        }

        /// <summary>
        /// Parses the first numeric version in a range expression.
        /// </summary>
        /// <param name="text">The version or range.</param>
        /// <returns>The version, or null when it cannot be parsed.</returns>
        private static Version? ParseVersion(string text)
        {
            Match match = VersionNumber.Match(text);
            if (!match.Success)
            {
                return null;
            }

            Version? version;
            return Version.TryParse(match.Groups["value"].Value, out version) ? version : null;
        }

        /// <summary>
        /// Maps an advisory severity to the finding severity.
        /// </summary>
        /// <param name="severity">The advisory severity.</param>
        /// <returns>The finding severity.</returns>
        private static FindingSeverity ParseSeverity(string severity)
        {
            switch (severity.ToLowerInvariant())
            {
                case "critical":
                    return FindingSeverity.Critical;
                case "medium":
                    return FindingSeverity.Medium;
                case "low":
                    return FindingSeverity.Low;
                default:
                    return FindingSeverity.High;
            }
        }

        /// <summary>
        /// One declared dependency and where it was declared.
        /// </summary>
        private sealed class DependencyUse
        {
            /// <summary>
            /// Creates a dependency use.
            /// </summary>
            /// <param name="package">The package name.</param>
            /// <param name="version">The declared version or range.</param>
            /// <param name="line">The one based line.</param>
            public DependencyUse(string package, string version, int line)
            {
                Package = package;
                Version = version;
                this.line = line;
            }

            /// <summary>
            /// The package name.
            /// </summary>
            public string Package { get; }

            /// <summary>
            /// The declared version or range.
            /// </summary>
            public string Version { get; }

            /// <summary>
            /// The one based line.
            /// </summary>
            public int line { get; }
        }
    }

    /// <summary>
    /// Fails when the code handles personal or confidential data but no inventory names its fields, purposes and
    /// retention periods; passes on a complete inventory; and does not apply when the code handles no such data.
    /// </summary>
    internal sealed class SharedDataInventoryCollector : SharedCollector
    {
        /// <summary>
        /// The markers that show the code handles data that must be inventoried.
        /// </summary>
        private static readonly string[] DataTokens =
        {
            "email", "phone", "postaladdress", "dateofbirth", "socialsecurity", "ssn", "patient", "diagnosis",
            "medicalrecord", "healthdata", "insurance", "creditcard", "accountnumber", "fullname"
        };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public SharedDataInventoryCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Validates the inventory entries, or fails when data is handled with no inventory at all.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            if (Scan.Inventory.Count == 0)
            {
                ScannedFile? data = FirstDataFile();
                if (data == null)
                {
                    NotApplicable(result, "The checkout handles no personal or confidential data and declares no data inventory.");
                    return;
                }

                Fail(result, InFile(
                    data.Path,
                    data.LineOfAny(DataTokens),
                    FindingSeverity.High,
                    "The code handles personal or confidential data but no data-inventory.yaml declares its fields, purposes and retention periods."));
                return;
            }

            foreach (PersonalDataEntry entry in Scan.Inventory)
            {
                if (string.IsNullOrWhiteSpace(entry.Field))
                {
                    result.Findings.Add(InFile(entry.FilePath, entry.line, FindingSeverity.High, "An inventory entry declares no field."));
                    continue;
                }

                if (string.IsNullOrWhiteSpace(entry.Purpose))
                {
                    result.Findings.Add(InFile(
                        entry.FilePath,
                        entry.line,
                        FindingSeverity.High,
                        "The inventory entry for " + entry.Field + " declares no purpose."));
                }

                if (string.IsNullOrWhiteSpace(entry.Retention))
                {
                    result.Findings.Add(InFile(
                        entry.FilePath,
                        entry.line,
                        FindingSeverity.High,
                        "The inventory entry for " + entry.Field + " declares no retention period."));
                }
            }

            if (result.Findings.Count > 0)
            {
                result.status = ControlStatus.Fail;
                return;
            }

            Pass(
                result,
                "The data inventory declares " + Scan.Inventory.Count + " field(s) with a purpose and a retention period.",
                Scan.Inventory[0].FilePath,
                Scan.Inventory[0].line);
        }

        /// <summary>
        /// Finds the first product source file that handles data requiring an inventory.
        /// </summary>
        /// <returns>The file, or null when none does.</returns>
        private ScannedFile? FirstDataFile()
        {
            foreach (ScannedFile file in Scan.CodeFiles())
            {
                if (IsTestSource(file.Path))
                {
                    continue;
                }

                foreach (string token in DataTokens)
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
    /// Reports a control that only a person can prove, such as an incident response plan or a training record, as
    /// <see cref="ControlStatus.NeedsHumanEvidence"/> with a checklist. It also records any file in the checkout that
    /// looks like the document, so the checklist is concrete.
    /// </summary>
    internal sealed class HumanEvidenceCollector : SharedCollector
    {
        /// <summary>
        /// The tokens that show a document or a configuration already exists.
        /// </summary>
        private readonly string[] evidenceTokens;

        /// <summary>
        /// What a person must supply.
        /// </summary>
        private readonly string[] checklist;

        /// <summary>
        /// Creates a human evidence collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        /// <param name="evidenceTokens">The tokens that show a supporting document or configuration exists.</param>
        /// <param name="checklist">What a person must supply.</param>
        public HumanEvidenceCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition, string[] evidenceTokens, string[] checklist)
            : base(scan, definition)
        {
            this.evidenceTokens = evidenceTokens;
            this.checklist = checklist;
        }

        /// <summary>
        /// Reports the control as needing human evidence, records any supporting file and fills the checklist.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            string reason = "A person must supply the document or attestation for this control.";
            foreach (string token in evidenceTokens)
            {
                // Match on word boundaries: the abbreviations SoA, NDA and BAA are short enough that a plain substring
                // search would point a reviewer at a file that only contains "reasonable", "standard" or "bandwidth".
                Regex pattern = new Regex("(?<!\\w)" + Regex.Escape(token) + "(?!\\w)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
                ScannedFile? file = null;
                int line = 0;
                foreach (ScannedFile candidate in Scan.Files)
                {
                    Match match = pattern.Match(candidate.Text);
                    if (!match.Success)
                    {
                        continue;
                    }

                    file = candidate;
                    line = LineOfMatch(candidate, match.Index);
                    break;
                }

                if (file == null)
                {
                    continue;
                }

                reason = "A file in the checkout mentions '" + token + "', but only a person can confirm the document is current and complete.";
                result.Evidence.Add(new EvidenceItem
                {
                    Kind = "document",
                    Description = "The checkout mentions '" + token + "'.",
                    FilePath = file.Path,
                    line = line
                });
                break;
            }

            NeedsHuman(result, reason, checklist);
        }

        /// <summary>
        /// Finds the one based line of a match in a scanned file.
        /// </summary>
        /// <param name="file">The scanned file.</param>
        /// <param name="index">The character index of the match.</param>
        /// <returns>The one based line.</returns>
        private static int LineOfMatch(ScannedFile file, int index)
        {
            int line = 1;
            for (int i = 0; i < index; i++)
            {
                if (file.Text[i] == '\n')
                {
                    line++;
                }
            }

            return line;
        }
    }
}
