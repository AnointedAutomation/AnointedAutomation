// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Logging;
using System;
using System.Globalization;
using Microsoft.Data.SqlClient;

namespace AnointedAutomation.Repository.SqlServer
{
    /// <summary>
    /// Builds and describes SQL Server connection strings without embedding credentials in logs.
    /// </summary>
    public static class SqlServerConnectionString
    {
        /// <summary>
        /// Builds a SQL Server connection string from <see cref="SqlServerConnectionOptions"/>.
        /// Passwords and access tokens are accepted from the options but never appear in log output.
        /// </summary>
        /// <param name="options">The validated connection options.</param>
        /// <returns>A connection string suitable for <see cref="SqlConnection"/>.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="options"/> is null.</exception>
        /// <exception cref="ArgumentException">The options fail validation.</exception>
        public static string Build(SqlServerConnectionOptions options)
        {
            ArgumentNullException.ThrowIfNull(options);
            options.Validate();

            SqlConnectionStringBuilder builder = new SqlConnectionStringBuilder
            {
                DataSource = options.DataSource,
                InitialCatalog = options.InitialCatalog,
                IntegratedSecurity = options.IntegratedSecurity,
                ConnectTimeout = options.ConnectTimeoutSeconds,
                Encrypt = options.Encrypt,
                TrustServerCertificate = options.TrustServerCertificate,
                Pooling = options.Pooling,
            };

            if (!string.IsNullOrEmpty(options.ApplicationName))
            {
                builder.ApplicationName = options.ApplicationName;
            }

            if (options.MaxPoolSize > 0)
            {
                builder.MaxPoolSize = options.MaxPoolSize;
            }

            if (options.IntegratedSecurity)
            {
                // Integrated (SSPI/Windows) authentication: no user id or password.
            }
            else if (options.AccessTokenProvider != null)
            {
                // The access token is resolved per-open on the helper; the connection string carries no secret.
            }
            else
            {
                builder.UserID = options.UserId;
                builder.Password = options.Password;
            }

            return builder.ConnectionString;
        }

        /// <summary>
        /// "database 'x' on server 'y'" for log lines, read from a connection string WITHOUT the user or password.
        /// Never throws.
        /// </summary>
        /// <param name="connectionString">The connection string, or null.</param>
        /// <returns>The description.</returns>
        public static string DescribeTarget(string? connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                return "(no connection string)";
            }

            try
            {
                SqlConnectionStringBuilder builder = new SqlConnectionStringBuilder { ConnectionString = connectionString };
                string? database = builder.InitialCatalog.Length == 0 ? "(unset)" : builder.InitialCatalog;
                string? server = builder.DataSource.Length == 0 ? "(unset)" : builder.DataSource;
                string auth = builder.IntegratedSecurity ? " (integrated security)" : string.Empty;
                return $"database '{database}' on server '{server}'{auth}";
            }
            catch (ArgumentException ex)
            {
                // The connection string itself is never logged: it may hold the user and password.
                LogMessage.Warning("SqlServerConnectionString.DescribeTarget: the connection string could not be parsed.", ex);
                return "(unparseable connection string)";
            }
        }

    }
}
