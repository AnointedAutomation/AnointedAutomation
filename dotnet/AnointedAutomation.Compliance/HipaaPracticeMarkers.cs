// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.EvidenceFindingLimits;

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
}
