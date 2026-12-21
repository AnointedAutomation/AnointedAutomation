// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text.RegularExpressions;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// The markers the HIPAA collectors share, kept in one place so the Security Rule checks cannot drift apart.
    /// </summary>
    internal static class HipaaPracticeMarkers
    {
        /// <summary>
        /// The markers that show the checkout authenticates a person or a service at all.
        /// </summary>
        public static readonly string[] AuthenticationTokens =
        {
            "addauthentication", "useauthentication", "jwtbearer", "jwt", "oauth", "openidconnect", "cookieauthentication",
            "signin", "login", "password"
        };

        /// <summary>
        /// The markers that show a credential is verified rather than merely accepted.
        /// </summary>
        public static readonly string[] CredentialVerificationTokens =
        {
            "code_challenge", "code_verifier", "pkce", "mfa", "totp", "webauthn", "argon2", "bcrypt", "pbkdf2", "scrypt",
            "passwordhash", "verifyhashedpassword", "hash_equals", "hashpassword", "verifysignature", "validatetoken"
        };

        /// <summary>
        /// The markers that show the checkout keeps data in a store whose integrity and access must be protected.
        /// </summary>
        public static readonly string[] DataStoreTokens =
        {
            "dbcontext", "mongoclient", "entityframework", "connectionstring", "dbconnection", "sequelize", "prisma",
            "jdbc", "database"
        };

        /// <summary>
        /// The markers that show a schema declares its PHI fields as sensitive and protects them.
        /// </summary>
        public static readonly string[] FieldProtectionTokens =
        {
            "protectedpersonaldata", "personaldata", "sensitive", "encrypt", "confidential", "mask", "redact",
            "skip logging", "nolog"
        };

        /// <summary>
        /// The markers that show an individual identity, rather than a shared account.
        /// </summary>
        public static readonly string[] IdentityTokens =
        {
            "userid", "user id", "username", "useridentity", "claimsidentity", "claimstypes", "sub", "subject"
        };

        /// <summary>
        /// The markers that show stored or transmitted data is checked for integrity.
        /// </summary>
        public static readonly string[] IntegrityTokens =
        {
            "hmac", "computehash", "sha256", "sha512", "checksum", "digitalsignature", "signaturealgorithm", "etag",
            "verifyintegrity"
        };

        /// <summary>
        /// Matches a PHI field name as a word, so a comment or a method such as <c>MaskSsn</c> is not a declaration.
        /// </summary>
        public static readonly Regex PhiField = new Regex(
            @"\b(?:ssn|socialsecuritynumber|dateofbirth|diagnosis|medicalrecordnumber|mrn|insuranceid|prescription|healthrecord)\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

        /// <summary>
        /// The fields that identify protected health information in a schema, a model or a log call.
        /// </summary>
        public static readonly string[] PhiFieldTokens =
        {
            "ssn", "socialsecuritynumber", "dateofbirth", "dob", "diagnosis", "medicalrecordnumber", "mrn",
            "insuranceid", "prescription", "healthrecord"
        };

        /// <summary>
        /// Matches a PHI field declared as a JSON schema property, such as <c>"ssn": { "type": "string" }</c>.
        /// </summary>
        public static readonly Regex PhiJsonProperty = new Regex(
            @"""\s*(?:ssn|socialsecuritynumber|dateofbirth|diagnosis|medicalrecordnumber|mrn|insuranceid|prescription|healthrecord)\s*""\s*:",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

        /// <summary>
        /// Matches a log, print or trace call that passes a PHI value, either as a structured-logging placeholder or as
        /// a member of a record. A message that only says "patient" without a field value is not a leak.
        /// </summary>
        public static readonly Regex PhiValueInLog = new Regex(
            @"\b(?:log|logger|console|trace|debug|print|audit)[\w.]*\s*\([^;\r\n]*(?:\{\s*(?:ssn|socialsecuritynumber|dateofbirth|dob|diagnosis|medicalrecordnumber|mrn|insuranceid|prescription|healthrecord)\b|\.\s*(?:ssn|socialsecuritynumber|dateofbirth|dob|diagnosis|medicalrecordnumber|mrn|insuranceid|prescription|healthrecord)\b)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

        /// <summary>
        /// Matches a query that reads from a PHI table, whether or not it names its columns.
        /// </summary>
        public static readonly Regex QueryFromPhi = new Regex(
            @"\bfrom\s+[`""\w.]*(?:patient|medical|health|phi|clinical)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

        /// <summary>
        /// Matches a query that reads every column of a PHI table, which is more than the minimum necessary.
        /// </summary>
        public static readonly Regex SelectAllFromPhi = new Regex(
            @"\bselect\s+\*\s+from\s+[`""\w.]*(?:patient|medical|health|phi|clinical)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

        /// <summary>
        /// The markers that show an idle timeout, a session lifetime or a token lifetime exists.
        /// </summary>
        public static readonly string[] SessionExpiryTokens =
        {
            "idletimeout", "idle timeout", "sessiontimeout", "session timeout", "expiretimespan", "slidingexpiration",
            "maxage", "expiresin", "expiration", "token lifetime", "timeout"
        };

        /// <summary>
        /// Matches a connection string or configuration that authenticates as a shared or default account, so no
        /// activity can be attributed to one person.
        /// </summary>
        public static readonly Regex SharedAccount = new Regex(
            @"\b(?:user\s*id|uid|user)\s*=\s*(?:sa|root|admin|administrator)\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

        /// <summary>
        /// Tells whether a line is a comment, so a document or an explanatory comment is never read as code.
        /// </summary>
        /// <param name="line">The line to inspect.</param>
        /// <returns>True when the line is a comment.</returns>
        public static bool IsComment(string line)
        {
            string trimmed = line.TrimStart();
            return trimmed.StartsWith("//", StringComparison.Ordinal)
                || trimmed.StartsWith("/*", StringComparison.Ordinal)
                || trimmed.StartsWith("*", StringComparison.Ordinal)
                || trimmed.StartsWith("#", StringComparison.Ordinal)
                || trimmed.StartsWith("<!--", StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// Fails when the checkout authenticates with a shared or default account, and passes on a per-user identity.
    /// </summary>
    internal sealed class HipaaUniqueUserIdCollector : SharedCollector
    {
        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public HipaaUniqueUserIdCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Fails on a shared account, passes on an individual identity and is not applicable without accounts.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            foreach (ScannedFile file in Scan.CodeOrConfigFiles())
            {
                if (IsTestSource(file.Path))
                {
                    continue;
                }

                string[] lines = file.Text.Split('\n');
                for (int i = 0; i < lines.Length; i++)
                {
                    if (HipaaPracticeMarkers.IsComment(lines[i]))
                    {
                        continue;
                    }

                    if (HipaaPracticeMarkers.SharedAccount.CheckedIsMatch(lines[i]))
                    {
                        Fail(result, InFile(
                            file.Path,
                            i + 1,
                            FindingSeverity.High,
                            "A connection string or configuration authenticates as a shared or default account, so no action can be attributed to one person."));
                        return;
                    }
                }
            }

            ScannedFile? identity = FirstNonTestCodeOrConfigWith(HipaaPracticeMarkers.IdentityTokens, out string? token);
            if (identity == null || token == null)
            {
                NotApplicable(result, "The checkout keeps no user accounts, so unique user identification does not apply to its code.");
                return;
            }

            Pass(result, "An individual user identity was found ('" + token + "').", identity.Path, identity.LineOf(token));
        }
    }

    /// <summary>
    /// Fails when authentication is configured but nothing verifies a credential, and passes on a verified factor.
    /// </summary>
    internal sealed class HipaaPersonAuthenticationCollector : SharedCollector
    {
        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public HipaaPersonAuthenticationCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Passes on a credential check, fails on authentication without one and is not applicable without authentication.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            ScannedFile? authentication = FirstNonTestCodeOrConfigWith(HipaaPracticeMarkers.AuthenticationTokens, out string? authenticationToken);
            if (authentication == null || authenticationToken == null)
            {
                NotApplicable(result, "The checkout authenticates nothing, so person or entity authentication does not apply to its code.");
                return;
            }

            ScannedFile? verification = FirstNonTestCodeOrConfigWith(HipaaPracticeMarkers.CredentialVerificationTokens, out string? verificationToken);
            if (verification != null && verificationToken != null)
            {
                Pass(result, "The checkout verifies a credential ('" + verificationToken + "').", verification.Path, verification.LineOf(verificationToken));
                return;
            }

            Fail(result, InFile(
                authentication.Path,
                authentication.LineOf(authenticationToken),
                FindingSeverity.High,
                "Authentication is configured but no credential verification (a password hash, a key check or a second factor) was found."));
        }
    }

    /// <summary>
    /// Fails when the checkout stores data with no integrity mechanism, and passes when stored data is hashed or signed.
    /// </summary>
    internal sealed class HipaaIntegrityCollector : SharedCollector
    {
        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public HipaaIntegrityCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Passes on an integrity check, fails on a data store without one and is not applicable without a data store.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            ScannedFile? integrity = FirstNonTestCodeOrConfigWith(HipaaPracticeMarkers.IntegrityTokens, out string? integrityToken);
            if (integrity != null && integrityToken != null)
            {
                Pass(result, "Stored data is checked for integrity ('" + integrityToken + "').", integrity.Path, integrity.LineOf(integrityToken));
                return;
            }

            ScannedFile? store = FirstNonTestCodeOrConfigWith(HipaaPracticeMarkers.DataStoreTokens, out string? storeToken);
            if (store == null || storeToken == null)
            {
                NotApplicable(result, "The checkout stores no electronic PHI, so integrity controls do not apply to its code.");
                return;
            }

            Fail(result, InFile(
                store.Path,
                store.LineOf(storeToken),
                FindingSeverity.High,
                "A data store is configured but no integrity mechanism (a hash, an HMAC, a checksum or a signature) was found."));
        }
    }

    /// <summary>
    /// Fails when authentication or session state exists with no expiry, and passes on an idle or token timeout.
    /// </summary>
    internal sealed class HipaaSessionLogoffCollector : SharedCollector
    {
        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public HipaaSessionLogoffCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Passes on an expiry, fails when a session has none and is not applicable without authentication.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            ScannedFile? expiry = FirstNonTestCodeOrConfigWith(HipaaPracticeMarkers.SessionExpiryTokens, out string? expiryToken);
            if (expiry != null && expiryToken != null)
            {
                Pass(result, "A session or token lifetime is configured ('" + expiryToken + "').", expiry.Path, expiry.LineOf(expiryToken));
                return;
            }

            ScannedFile? authentication = FirstNonTestCodeOrConfigWith(HipaaPracticeMarkers.AuthenticationTokens, out string? authenticationToken);
            if (authentication == null || authenticationToken == null)
            {
                NotApplicable(result, "The checkout keeps no session, so automatic logoff does not apply to its code.");
                return;
            }

            Fail(result, InFile(
                authentication.Path,
                authentication.LineOf(authenticationToken),
                FindingSeverity.High,
                "Authentication or session state is configured but no idle timeout or token lifetime was found."));
        }
    }

    /// <summary>
    /// Fails when a log, print or trace call passes a PHI field, because the log then holds protected health information.
    /// </summary>
    internal sealed class HipaaPhiInLogsCollector : SharedCollector
    {
        /// <summary>
        /// The maximum number of findings one control reports.
        /// </summary>
        private const int MaxFindings = 25;

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public HipaaPhiInLogsCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Reports every log call that carries a PHI value, and passes when no log call does.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            foreach (ScannedFile file in Scan.CodeFiles())
            {
                if (IsTestSource(file.Path))
                {
                    continue;
                }

                string[] lines = file.Text.Split('\n');
                for (int i = 0; i < lines.Length && result.Findings.Count < MaxFindings; i++)
                {
                    if (HipaaPracticeMarkers.IsComment(lines[i]))
                    {
                        continue;
                    }

                    if (!HipaaPracticeMarkers.PhiValueInLog.CheckedIsMatch(lines[i]))
                    {
                        continue;
                    }

                    result.status = ControlStatus.Fail;
                    result.Findings.Add(InFile(
                        file.Path,
                        i + 1,
                        FindingSeverity.Critical,
                        "A log or trace call passes a PHI field, so the log itself becomes protected health information."));
                }
            }

            if (result.Findings.Count == 0)
            {
                Pass(result, "No log, print or trace call carries a PHI field.");
            }
        }
    }

    /// <summary>
    /// Fails when a schema or model declares a PHI field without a protection marker, and passes when it protects them.
    /// </summary>
    internal sealed class HipaaPhiSchemaCollector : SharedCollector
    {
        /// <summary>
        /// The maximum number of findings one control reports.
        /// </summary>
        private const int MaxFindings = 25;

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public HipaaPhiSchemaCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Reports every unprotected PHI field, passes when the declared fields are protected and is not applicable
        /// when no PHI field is declared.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            ScannedFile? protectedFile = null;
            int protectedLine = 0;
            string? protectionToken = null;
            foreach (ScannedFile file in Scan.CodeFiles())
            {
                if (IsTestSource(file.Path))
                {
                    continue;
                }

                CheckFields(file, result, ref protectedFile, ref protectedLine, ref protectionToken);
            }

            if (result.Findings.Count > 0)
            {
                return;
            }

            if (protectedFile == null || protectedLine == 0 || protectionToken == null)
            {
                NotApplicable(result, "The checkout declares no PHI field in a schema or model, so PHI schema protection does not apply to its code.");
                return;
            }

            Pass(
                result,
                "A schema or model declares its PHI fields with a protection marker ('" + protectionToken + "').",
                protectedFile.Path,
                protectedLine);
        }

        private void CheckFields(ScannedFile file, ControlResult result, ref ScannedFile? protectedFile, ref int protectedLine, ref string? protectionToken)
        {
            string? fileToken = FirstTokenIn(file, HipaaPracticeMarkers.FieldProtectionTokens);
            string[] lines = file.Text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                if (HipaaPracticeMarkers.IsComment(lines[i]) || !DeclaresPhi(lines[i]))
                {
                    continue;
                }

                if (fileToken != null)
                {
                    if (protectedFile == null)
                    {
                        protectedFile = file;
                        protectedLine = i + 1;
                        protectionToken = fileToken;
                    }

                    continue;
                }

                if (result.Findings.Count < MaxFindings)
                {
                    result.status = ControlStatus.Fail;
                    result.Findings.Add(InFile(
                        file.Path,
                        i + 1,
                        FindingSeverity.High,
                        "A schema or model declares a PHI field with no protection marker, so nothing shows the field is encrypted, masked or excluded from logs."));
                }
            }
        }

        /// <summary>
        /// Tells whether a line declares a PHI field, so a comment or a method name is not a declaration.
        /// </summary>
        /// <param name="line">The line to inspect.</param>
        /// <returns>True when the line is a declaration shape.</returns>
        private static bool DeclaresPhi(string line)
        {
            if (!HipaaPracticeMarkers.PhiField.CheckedIsMatch(line))
            {
                return false;
            }

            return line.Contains("{ get", StringComparison.OrdinalIgnoreCase)
                || line.Contains("{get", StringComparison.OrdinalIgnoreCase)
                || line.Contains("varchar", StringComparison.OrdinalIgnoreCase)
                || line.Contains("column", StringComparison.OrdinalIgnoreCase)
                || HipaaPracticeMarkers.PhiJsonProperty.CheckedIsMatch(line);
        }

    }

    /// <summary>
    /// Fails when a query reads every column of a PHI table, and passes when the query names the columns it needs.
    /// </summary>
    internal sealed class HipaaMinimumNecessaryCollector : SharedCollector
    {
        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public HipaaMinimumNecessaryCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Fails on a select-all PHI query, passes on a query that names its columns and is not applicable without one.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            ScannedFile? phiQuery = null;
            foreach (ScannedFile file in Scan.CodeFiles())
            {
                if (IsTestSource(file.Path))
                {
                    continue;
                }

                if (HasOverbroadQuery(file, result, ref phiQuery))
                {
                    return;
                }
            }

            if (phiQuery != null)
            {
                Pass(
                    result,
                    "The queries against PHI tables name the columns they read.",
                    phiQuery.Path,
                    Math.Max(1, phiQuery.LineOfAny("from patient", "from medical", "from health", "from phi", "from clinical")));
                return;
            }

            NotApplicable(result, "The checkout runs no query against a PHI table, so minimum necessary does not apply to its code.");
        }

        private bool HasOverbroadQuery(ScannedFile file, ControlResult result, ref ScannedFile? phiQuery)
        {
            string[] lines = file.Text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                if (HipaaPracticeMarkers.IsComment(lines[i]))
                {
                    continue;
                }

                if (HipaaPracticeMarkers.SelectAllFromPhi.CheckedIsMatch(lines[i]))
                {
                    Fail(result, InFile(
                        file.Path,
                        i + 1,
                        FindingSeverity.Medium,
                        "A query reads every column of a PHI table, which is more than the minimum necessary for the task."));
                    return true;
                }

                if (phiQuery == null && HipaaPracticeMarkers.QueryFromPhi.CheckedIsMatch(lines[i]))
                {
                    phiQuery = file;
                }
            }
            return false;
        }
    }
}
