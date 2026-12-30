// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.ETL;
using Npgsql;

namespace AnointedAutomation.Adapter.PostgreSql
{
    /// <summary>Builds Npgsql connections from a connection string or a typed profile and credential reference.</summary>
    internal static class PostgreSqlConnectionFactory
    {
        private const string ApplicationName = "AnointedAutomation.ETL";
        private const int ConnectTimeoutSeconds = 15;

        internal static Func<CancellationToken, Task<DbConnection>> Create(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new ArgumentException("The connection string must not be empty.", nameof(connectionString));
            }

            NpgsqlConnectionStringBuilder builder = new NpgsqlConnectionStringBuilder(connectionString);
            string validated = builder.ConnectionString;
            return cancellationToken => CreateConnectionAsync(validated, cancellationToken);
        }

        internal static Func<CancellationToken, Task<DbConnection>> Create(ConnectionProfile profile, ICredentialProvider credentialProvider, string username, CredentialRole role)
        {
            if (profile == null)
            {
                throw new ArgumentNullException(nameof(profile));
            }

            if (credentialProvider == null)
            {
                throw new ArgumentNullException(nameof(credentialProvider));
            }

            if (string.IsNullOrWhiteSpace(username))
            {
                throw new ArgumentException("The database username must not be empty.", nameof(username));
            }

            if (role != CredentialRole.Read && role != CredentialRole.Write)
            {
                throw new ArgumentException("The credential role must be read or write.", nameof(role));
            }

            CredentialRef credentialRef = role == CredentialRole.Read ? profile.ReadCredentials : profile.WriteCredentials;
            return cancellationToken => ResolveConnectionAsync(profile, credentialProvider, username, credentialRef, cancellationToken);
        }

        private static string BuildConnectionString(ConnectionProfile profile, string username, string secret)
        {
            if (string.IsNullOrWhiteSpace(secret))
            {
                throw new InvalidOperationException("The resolved database secret is empty.");
            }

            NpgsqlConnectionStringBuilder builder = new NpgsqlConnectionStringBuilder();
            builder.Host = profile.Host;
            builder.Port = profile.Port;
            builder.Database = profile.Database;
            builder.Username = username;
            builder.Password = secret;
            builder.ApplicationName = ApplicationName;
            builder.Timeout = ConnectTimeoutSeconds;
            builder.CommandTimeout = PostgreSqlTypeMap.CommandTimeoutSeconds;
            if (!profile.TrustPolicy.RequireSsl)
            {
                builder.SslMode = SslMode.Disable;
            }
            else if (profile.TrustPolicy.AllowInvalidCertificate)
            {
                builder.SslMode = SslMode.Require;
            }
            else
            {
                builder.SslMode = SslMode.VerifyFull;
            }

            return builder.ConnectionString;
        }

        private static Task<DbConnection> CreateConnectionAsync(string connectionString, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            DbConnection connection = new NpgsqlConnection(connectionString);
            return Task.FromResult(connection);
        }

        private static async Task<DbConnection> ResolveConnectionAsync(ConnectionProfile profile, ICredentialProvider credentialProvider, string username, CredentialRef credentialRef, CancellationToken cancellationToken)
        {
            string secret = await credentialProvider.ResolveAsync(credentialRef, cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            string connectionString = BuildConnectionString(profile, username, secret);
            return new NpgsqlConnection(connectionString);
        }
    }
}
