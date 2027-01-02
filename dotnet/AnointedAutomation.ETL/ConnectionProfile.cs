// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data.Common;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography.X509Certificates;

namespace AnointedAutomation.ETL
{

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
        /// Builds a connection string for a role with a resolved credential. Values are quoted and
        /// escaped, so a secret containing ';', '=' or quotes cannot add or override DSN keys.
        /// Never log the result; pass it through <see cref="ConnectionStringRedactor.Redact"/> before
        /// any log or error message.
        /// </summary>
        /// <param name="role">The connection role, read or write; <see cref="CredentialRole.Unknown"/> is illegal.</param>
        /// <param name="username">The database username from the resolved credential; must not be empty.</param>
        /// <param name="secret">The resolved secret; must not be empty.</param>
        /// <returns>The connection string.</returns>
        /// <exception cref="ArgumentException">Thrown when the role, username or secret is empty.</exception>
        public string BuildDsn(CredentialRole role, string username, string secret)
        {
            if (role != CredentialRole.Read && role != CredentialRole.Write)
            {
                throw new ArgumentException("The role must be read or write.", nameof(role));
            }

            if (string.IsNullOrWhiteSpace(username))
            {
                throw new ArgumentException("The username must not be empty.", nameof(username));
            }

            if (ContainsAny(username, ";=\"'\r\n") || ContainsWhitespaceOrControl(username))
            {
                throw new ArgumentException("The username contains an illegal character.", nameof(username));
            }

            if (string.IsNullOrWhiteSpace(secret))
            {
                throw new ArgumentException("The secret must not be empty.", nameof(secret));
            }

            DbConnectionStringBuilder builder = new DbConnectionStringBuilder();
            builder["Provider"] = Provider;
            builder["Host"] = Host;
            builder["Port"] = Port.ToString(CultureInfo.InvariantCulture);
            builder["Database"] = Database;
            builder["Username"] = username;
            builder["Password"] = secret;
            builder["SSL"] = TrustPolicy.RequireSsl ? "true" : "false";
            return builder.ConnectionString;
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
}
