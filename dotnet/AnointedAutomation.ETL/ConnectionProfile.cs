// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography.X509Certificates;

namespace AnointedAutomation.ETL
{
    /// <summary>
    /// Opaque credential reference. Holds only a provider id and a credential key, never secret
    /// material. The secret is resolved by an <see cref="ICredentialProvider"/> at execution time.
    /// The reference is safe to store in a migration plan; it is never logged or embedded in a URI.
    /// </summary>
    public sealed class CredentialRef
    {
        /// <summary>Creates a credential reference for a provider and key.</summary>
        /// <param name="providerId">The id of the credential provider that holds the secret.</param>
        /// <param name="key">The key or name of the secret inside the provider.</param>
        /// <exception cref="ArgumentException">Thrown when either value is empty.</exception>
        public CredentialRef(string providerId, string key)
        {
            if (string.IsNullOrWhiteSpace(providerId))
            {
                throw new ArgumentException("The credential provider id must not be empty.", nameof(providerId));
            }

            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("The credential key must not be empty.", nameof(key));
            }

            ProviderId = providerId;
            Key = key;
        }

        /// <summary>Gets the key or name of the secret inside the provider. This is not secret material.</summary>
        public string Key { get; }

        /// <summary>Gets the id of the credential provider that holds the secret.</summary>
        public string ProviderId { get; }

        /// <summary>Returns a masked representation; the key is not printed.</summary>
        /// <returns>The masked text.</returns>
        public override string ToString()
        {
            return "*****";
        }
    }

    /// <summary>
    /// Typed connection profile for a source or target data migration endpoint.
    /// Carries no secrets; credential references are resolved by an <see cref="ICredentialProvider"/>
    /// at execution time only.
    /// </summary>
    public sealed class ConnectionProfile
    {
        /// <summary>Creates a connection profile.</summary>
        /// <param name="provider">The logical provider name (for example "sql", "salesforce", "mongodb").</param>
        /// <param name="host">The connection host; a scheme, path or whitespace is illegal.</param>
        /// <param name="port">The connection port, from 1 to 65535.</param>
        /// <param name="database">The database or namespace name; path separators are illegal.</param>
        /// <param name="trustPolicy">The trust policy for TLS and certificate validation.</param>
        /// <param name="readCredentials">Opaque credential reference for read operations.</param>
        /// <param name="writeCredentials">Opaque credential reference for write operations.</param>
        /// <exception cref="ArgumentException">Thrown when a required value is empty or malformed.</exception>
        /// <exception cref="ArgumentNullException">Thrown when a reference is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the port is outside 1 to 65535.</exception>
        public ConnectionProfile(
            string provider,
            string host,
            int port,
            string database,
            TrustPolicy trustPolicy,
            CredentialRef readCredentials,
            CredentialRef writeCredentials)
        {
            RequireProvider(provider, nameof(provider));
            RequireHost(host, nameof(host));
            if (port < 1 || port > 65535)
            {
                throw new ArgumentOutOfRangeException(nameof(port), "Port must be between 1 and 65535.");
            }

            RequireDatabase(database, nameof(database));
            if (trustPolicy == null)
            {
                throw new ArgumentNullException(nameof(trustPolicy));
            }

            if (readCredentials == null)
            {
                throw new ArgumentNullException(nameof(readCredentials));
            }

            if (writeCredentials == null)
            {
                throw new ArgumentNullException(nameof(writeCredentials));
            }

            Provider = provider;
            Host = host;
            Port = port;
            Database = database;
            TrustPolicy = trustPolicy;
            ReadCredentials = readCredentials;
            WriteCredentials = writeCredentials;
        }

        /// <summary>Gets the database or namespace name.</summary>
        public string Database { get; }

        /// <summary>Gets the connection host.</summary>
        public string Host { get; }

        /// <summary>Gets the connection port.</summary>
        public int Port { get; }

        /// <summary>Gets the logical provider name.</summary>
        public string Provider { get; }

        /// <summary>Gets the opaque credential reference for read operations.</summary>
        public CredentialRef ReadCredentials { get; }

        /// <summary>Gets the trust policy for TLS and certificate validation.</summary>
        public TrustPolicy TrustPolicy { get; }

        /// <summary>Gets the opaque credential reference for write operations.</summary>
        public CredentialRef WriteCredentials { get; }

        /// <summary>
        /// Builds a connection string with a secret resolved at execution time. Never log the result;
        /// pass it through <see cref="ConnectionStringRedactor.Redact"/> before any log or error message.
        /// </summary>
        /// <param name="secret">The resolved write secret; must not be empty.</param>
        /// <returns>The connection string.</returns>
        /// <exception cref="ArgumentException">Thrown when the secret is empty.</exception>
        public string BuildDsn(string secret)
        {
            if (string.IsNullOrWhiteSpace(secret))
            {
                throw new ArgumentException("The secret must not be empty.", nameof(secret));
            }

            return "Provider=" + Provider
                + ";Host=" + Host
                + ";Port=" + Port.ToString(CultureInfo.InvariantCulture)
                + ";Database=" + Database
                + ";Username=" + WriteCredentials.Key
                + ";Password=" + secret
                + ";SSL=" + (TrustPolicy.RequireSsl ? "true" : "false");
        }

        /// <summary>Returns a redacted description of the endpoint; it never contains a secret.</summary>
        /// <returns>The redacted endpoint text.</returns>
        public string ToRedactedString()
        {
            return Provider + "://" + Host + ":" + Port.ToString(CultureInfo.InvariantCulture) + "/" + Database
                + " (read=" + ReadCredentials.ProviderId + "/" + ReadCredentials.Key
                + ", write=" + WriteCredentials.ProviderId + "/" + WriteCredentials.Key + ")";
        }

        private static void RequireDatabase(string database, string parameterName)
        {
            if (string.IsNullOrWhiteSpace(database))
            {
                throw new ArgumentException("The database must not be empty.", parameterName);
            }

            if (ContainsAny(database, "/\\;?#") || ContainsWhitespaceOrControl(database)
                || database.Contains("..", StringComparison.Ordinal))
            {
                throw new ArgumentException("The database name contains an illegal path or control character.", parameterName);
            }
        }

        private static void RequireHost(string host, string parameterName)
        {
            if (string.IsNullOrWhiteSpace(host))
            {
                throw new ArgumentException("The host must not be empty.", parameterName);
            }

            if (ContainsAny(host, "/\\;?#@") || ContainsWhitespaceOrControl(host)
                || host.Contains("://", StringComparison.Ordinal))
            {
                throw new ArgumentException("The host is not a legal endpoint; a scheme, path, query or whitespace is not allowed.", parameterName);
            }
        }

        private static void RequireProvider(string provider, string parameterName)
        {
            if (string.IsNullOrWhiteSpace(provider))
            {
                throw new ArgumentException("The provider must not be empty.", parameterName);
            }

            for (int i = 0; i < provider.Length; i++)
            {
                char c = provider[i];
                bool allowed = char.IsLetterOrDigit(c) || c == '-' || c == '_' || c == '.';
                if (!allowed)
                {
                    throw new ArgumentException("The provider name contains an illegal character.", parameterName);
                }
            }
        }

        private static bool ContainsAny(string value, string characters)
        {
            for (int i = 0; i < value.Length; i++)
            {
                if (characters.IndexOf(value[i]) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool ContainsWhitespaceOrControl(string value)
        {
            for (int i = 0; i < value.Length; i++)
            {
                if (char.IsWhiteSpace(value[i]) || char.IsControl(value[i]))
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>
    /// Trust policy for TLS certificate validation. This is the single source of truth for TLS:
    /// <see cref="RequireSsl"/> controls whether TLS is required.
    /// </summary>
    public sealed class TrustPolicy
    {
        /// <summary>Creates a trust policy.</summary>
        /// <param name="requireSsl">When true, TLS is required.</param>
        /// <param name="allowInvalidCertificate">When true, certificate validation is skipped. Requires TLS.</param>
        /// <param name="allowedSubjectNames">Optional allowed subject name(s). The list is copied.</param>
        /// <exception cref="ArgumentNullException">Thrown when the subject name list is null.</exception>
        /// <exception cref="ArgumentException">Thrown when a subject name is empty or invalid.</exception>
        public TrustPolicy(bool requireSsl = true, bool allowInvalidCertificate = false, params string[] allowedSubjectNames)
        {
            if (allowedSubjectNames == null)
            {
                throw new ArgumentNullException(nameof(allowedSubjectNames));
            }

            if (!requireSsl && allowInvalidCertificate)
            {
                throw new ArgumentException("Allowing an invalid certificate requires TLS to be required.", nameof(allowInvalidCertificate));
            }

            List<string> copy = new List<string>(allowedSubjectNames.Length);
            for (int i = 0; i < allowedSubjectNames.Length; i++)
            {
                string name = allowedSubjectNames[i];
                if (string.IsNullOrWhiteSpace(name))
                {
                    throw new ArgumentException("An allowed subject name must not be empty.", nameof(allowedSubjectNames));
                }

                copy.Add(name);
            }

            RequireSsl = requireSsl;
            AllowInvalidCertificate = allowInvalidCertificate;
            AllowedSubjectNames = new ReadOnlyCollection<string>(copy);
        }

        /// <summary>Gets the immutable allowed subject names for certificate validation.</summary>
        public IReadOnlyList<string> AllowedSubjectNames { get; }

        /// <summary>Gets whether invalid certificates are allowed.</summary>
        public bool AllowInvalidCertificate { get; }

        /// <summary>Gets whether TLS is required.</summary>
        public bool RequireSsl { get; }

        /// <summary>Validates a certificate against this trust policy and a host name.</summary>
        /// <param name="certificate">The server certificate to check.</param>
        /// <param name="host">The endpoint host name to match when no allowed subject names are set.</param>
        /// <exception cref="ArgumentNullException">Thrown when the certificate is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the host is empty.</exception>
        /// <exception cref="TlsCertificateValidationException">Thrown when the certificate is expired, not yet valid or does not match the host or allowed subject names.</exception>
        public void ValidateCertificate(X509Certificate2 certificate, string host)
        {
            if (certificate == null)
            {
                throw new ArgumentNullException(nameof(certificate));
            }

            if (string.IsNullOrWhiteSpace(host))
            {
                throw new ArgumentException("The host must not be empty.", nameof(host));
            }

            if (AllowInvalidCertificate)
            {
                return;
            }

            DateTime nowUtc = DateTime.UtcNow;
            if (certificate.NotBefore.ToUniversalTime() > nowUtc || certificate.NotAfter.ToUniversalTime() < nowUtc)
            {
                throw new TlsCertificateValidationException("The certificate for host '" + host + "' is expired or not yet valid.");
            }

            if (AllowedSubjectNames.Count > 0)
            {
                for (int i = 0; i < AllowedSubjectNames.Count; i++)
                {
                    if (MatchesName(certificate, AllowedSubjectNames[i]))
                    {
                        return;
                    }
                }

                throw new TlsCertificateValidationException("The certificate for host '" + host + "' does not match an allowed subject name.");
            }

            if (!MatchesName(certificate, host))
            {
                throw new TlsCertificateValidationException("The certificate subject does not match host '" + host + "'.");
            }
        }

        private static bool MatchesName(X509Certificate2 certificate, string name)
        {
            X509SubjectAlternativeNameExtension? san = null;
            foreach (X509Extension extension in certificate.Extensions)
            {
                if (extension is X509SubjectAlternativeNameExtension found)
                {
                    san = found;
                    break;
                }
            }

            if (san != null && san.EnumerateDnsNames().Any(dnsName => string.Equals(dnsName, name, StringComparison.OrdinalIgnoreCase)))
            {
                return true;
            }

            string simpleName = certificate.GetNameInfo(X509NameType.SimpleName, false);
            return string.Equals(simpleName, name, StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>Thrown when a server certificate fails the trust policy validation.</summary>
    public sealed class TlsCertificateValidationException : InvalidOperationException
    {
        /// <summary>Creates the exception.</summary>
        /// <param name="message">A safe message that must not contain secrets.</param>
        public TlsCertificateValidationException(string message)
            : base(message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                throw new ArgumentException("The message must not be empty.", nameof(message));
            }
        }
    }
}
