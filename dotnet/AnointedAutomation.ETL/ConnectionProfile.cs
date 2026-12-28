// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text.Json.Serialization;

namespace AnointedAutomation.ETL
{
    /// <summary>
    /// Opaque credential reference. Holds no secret material; the value is resolved
    /// at execution time. Treat as zero-length when serialized; never log, never
    /// embed in URI, never export.
    /// </summary>
    public sealed class CredentialRef
    {
        private readonly string _value;

/// <summary>Creates an empty (unresolved) credential reference.</summary>
        public CredentialRef()
        {
            _value = string.Empty;
        }

        /// <summary>Creates a credential reference from a secret.</summary>
        /// <param name="secret">The secret value; must not be empty.</param>
        public CredentialRef(string secret)
        {
            if (string.IsNullOrWhiteSpace(secret))
            {
                throw new ArgumentException("The secret must not be empty.", nameof(secret));
            }

            _value = secret;
        }

        /// <summary>Gets the raw secret value.</summary>
        /// <exception cref="InvalidOperationException">Thrown when materialized.</exception>
        public string GetValue()
        {
            if (string.IsNullOrEmpty(_value))
            {
                throw new InvalidOperationException("The credential reference has no secret material; resolve via a CredentialProvider.");
            }

            return _value;
        }

        /// <summary>Returns true when the reference contains secret material.</summary>
        public bool HasValue => !string.IsNullOrEmpty(_value);

        /// <summary>Implicit conversion from string to CredentialRef.</summary>
        public static implicit operator CredentialRef(string value) => new CredentialRef(value);

        /// <summary>Implicit conversion from CredentialRef to string (materializes the secret).</summary>
        public static implicit operator string(CredentialRef refs) => refs.GetValue();

        /// <summary>String representation masks the secret.</summary>
        public override string ToString()
        {
            if (string.IsNullOrEmpty(_value))
            {
                return "(empty)";
            }

            return "*****";
        }
    }

    /// <summary>
    /// Typed connection profile for a source or target data migration endpoint.
    /// Carries no secrets; credential references are resolved by a 
    /// at execution time only.
    /// </summary>
    public sealed class ConnectionProfile
    {
        /// <summary>Creates a connection profile.</summary>
        /// <param name="provider">The logical provider name (e.g. "sql", "salesforce", "mongodb").</param>
        /// <param name="host">The connection host.</param>
        /// <param name="port">The connection port.</param>
        /// <param name="database">The database/namespace name.</param>
        /// <param name="ssl">True when TLS is required.</param>
        /// <param name="trustPolicy">The trust policy for certificate validation.</param>
        /// <param name="readCredentials">Credential reference for read operations.</param>
        /// <param name="writeCredentials">Credential reference for write operations.</param>
        /// <exception cref="ArgumentException">Thrown when required fields are missing.</exception>
        public ConnectionProfile(
            string provider,
            string host,
            int port,
            string database,
            bool ssl,
            TrustPolicy trustPolicy,
            CredentialRef readCredentials,
            CredentialRef writeCredentials)
        {
            if (string.IsNullOrWhiteSpace(provider))
            {
                throw new ArgumentException("The provider must not be empty.", nameof(provider));
            }

            if (string.IsNullOrWhiteSpace(host))
            {
                throw new ArgumentException("The host must not be empty.", nameof(host));
            }

            if (port < 1 || port > 65535)
            {
                throw new ArgumentOutOfRangeException(nameof(port), "Port must be between 1 and 65535.");
            }

            if (string.IsNullOrWhiteSpace(database))
            {
                throw new ArgumentException("The database must not be empty.", nameof(database));
            }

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
            Ssl = ssl;
            TrustPolicy = trustPolicy;
            ReadCredentials = readCredentials;
            WriteCredentials = writeCredentials;
        }

        /// <summary>Gets the logical provider name.</summary>
        public string Provider { get; }

        /// <summary>Gets the connection host.</summary>
        public string Host { get; }

        /// <summary>Gets the connection port.</summary>
        public int Port { get; }

        /// <summary>Gets the database/namespace name.</summary>
        public string Database { get; }

        /// <summary>Gets whether TLS is required.</summary>
        public bool Ssl { get; }

        /// <summary>Gets the trust policy for certificate validation.</summary>
        public TrustPolicy TrustPolicy { get; }

        /// <summary>Gets the credential reference for read operations.</summary>
        public CredentialRef ReadCredentials { get; }

        /// <summary>Gets the credential reference for write operations.</summary>
        public CredentialRef WriteCredentials { get; }
    }

    /// <summary>
    /// Trust policy for TLS certificate validation.
    /// Configures the level of certificate trust for connections.
    /// </summary>
    public sealed class TrustPolicy
    {
        /// <summary>Creates a trust policy.</summary>
        /// <param name="requireSsl">When true, TLS is required.</param>
        /// <param name="allowInvalidCertificate">When true, invalid certificates are accepted.</param>
        /// <param name="allowedSubjectNames">Optional allowed subject name(s).</param>
        public TrustPolicy(bool requireSsl = true, bool allowInvalidCertificate = false, params string[] allowedSubjectNames)
        {
            RequireSsl = requireSsl;
            AllowInvalidCertificate = allowInvalidCertificate;
            AllowedSubjectNames = allowedSubjectNames.Length > 0 ? allowedSubjectNames : Array.Empty<string>();
        }

        /// <summary>Gets whether TLS is required.</summary>
        public bool RequireSsl { get; }

        /// <summary>Gets whether invalid certificates are allowed.</summary>
        public bool AllowInvalidCertificate { get; }

        /// <summary>Gets the allowed subject names for certificate validation.</summary>
        public string[] AllowedSubjectNames { get; }
    }
}