// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Repository.SqlServer
{
    /// <summary>
    /// Connection options for a SQL Server target. Exactly one authentication mode is active:
    /// integrated security, an explicit user id and password, or an access-token provider.
    /// </summary>
    public sealed class SqlServerConnectionOptions
    {

        private const string AaDuplicateLiteral1 = "UserId";
        /// <summary>
        /// Optional async access-token provider. When set, the resolved token is used for authentication instead
        /// of a password. The caller is responsible for refreshing and caching the token.
        /// </summary>
        public Func<CancellationToken, ValueTask<string?>>? AccessTokenProvider { get; set; }

        /// <summary>
        /// The application name sent to the server, for identification in session metadata.
        /// </summary>
        public string? ApplicationName { get; set; }

        /// <summary>
        /// The connection timeout in seconds. Defaults to 30.
        /// </summary>
        public int ConnectTimeoutSeconds { get; set; } = 30;

        /// <summary>
        /// The server instance, for example <c>localhost</c>, <c>localhost\\SQLEXPRESS</c> or <c>tcp:localhost,1433</c>. Required.
        /// </summary>
        public string? DataSource { get; set; }

        /// <summary>
        /// True to encrypt the connection. Defaults to true, matching the Microsoft.Data.SqlClient default behavior.
        /// </summary>
        public bool Encrypt { get; set; } = true;

        /// <summary>
        /// The initial database (catalog). Required.
        /// </summary>
        public string? InitialCatalog { get; set; }

        /// <summary>
        /// True to use integrated (Windows/SSPI) authentication; no user id or password is required.
        /// </summary>
        public bool IntegratedSecurity { get; set; }

        /// <summary>
        /// The maximum pool size. Zero means the provider default.
        /// </summary>
        public int MaxPoolSize { get; set; }

        /// <summary>
        /// The login password. A secret: never logged or embedded in a connection string that is written to a log.
        /// Required when <see cref="IntegratedSecurity"/> is false and no access-token provider is set.
        /// </summary>
        public string? Password { get; set; }

        /// <summary>
        /// True to enable connection pooling. Defaults to true.
        /// </summary>
        public bool Pooling { get; set; } = true;

        /// <summary>
        /// True to trust the server certificate when encryption is used. Defaults to false.
        /// </summary>
        public bool TrustServerCertificate { get; set; }

        /// <summary>
        /// The login user id. Required when <see cref="IntegratedSecurity"/> is false and no access-token provider is set.
        /// </summary>
        public string? UserId { get; set; }

        /// <summary>
        /// Validates the options and throws when a required value is missing or an authentication mode is ambiguous.
        /// </summary>
        /// <exception cref="ArgumentException">The options are ambiguous or invalid.</exception>
        /// <exception cref="ArgumentNullException">A required value is null.</exception>
        /// <summary>
        /// Returns a description of the connection target without any credentials.
        /// </summary>
        /// <param name="options">The options, or null.</param>
        /// <returns>A server/database description safe to log.</returns>
        public static string DescribeTarget(SqlServerConnectionOptions? options)
        {
            if (options == null)
            {
                return "(no options)";
            }

            return $"database '{(options.InitialCatalog == null ? "(unset)" : options.InitialCatalog)}' on server '{(options.DataSource == null ? "(unset)" : options.DataSource)}'" +
                   (options.IntegratedSecurity ? " (integrated security)" : string.Empty);
        }

        /// <summary>
        /// Validates the options and throws when a required value is missing or an authentication mode is ambiguous.
        /// </summary>
        /// <exception cref="ArgumentException">The options are ambiguous or invalid.</exception>
        /// <exception cref="ArgumentNullException">A required value is null.</exception>
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(DataSource))
            {
                ThrowRequired("DataSource", "SqlServerConnectionOptions.DataSource is required.");
            }

            if (string.IsNullOrWhiteSpace(InitialCatalog))
            {
                ThrowRequired("InitialCatalog", "SqlServerConnectionOptions.InitialCatalog is required.");
            }

            ValidateAuthenticationMode();
        }

        private static void ThrowCombined(string paramName, string message)
        {
            throw new ArgumentException(message, paramName);
        }

        private static void ThrowRequired(string paramName, string message)
        {
            throw new ArgumentNullException(paramName, message);
        }

        private void ValidateAuthenticationMode()
        {
            if (IntegratedSecurity)
            {
                if (AccessTokenProvider != null)
                {
                    ThrowCombined("AccessTokenProvider", "Integrated security and an access-token provider cannot both be set.");
                }

                if (UserId != null || Password != null)
                {
                    ThrowCombined(AaDuplicateLiteral1, "Integrated security cannot be combined with an explicit user id or password.");
                }

                return;
            }

            if (AccessTokenProvider != null)
            {
                if (UserId != null || Password != null)
                {
                    ThrowCombined(AaDuplicateLiteral1, "An access-token provider cannot be combined with an explicit user id or password.");
                }

                return;
            }

            if (string.IsNullOrWhiteSpace(UserId))
            {
                ThrowRequired(AaDuplicateLiteral1, "SqlServerConnectionOptions.UserId is required when integrated security and an access-token provider are both unset.");
            }

            if (string.IsNullOrWhiteSpace(Password))
            {
                ThrowRequired("Password", "SqlServerConnectionOptions.Password is required when integrated security and an access-token provider are both unset.");
            }
        }

    }
}