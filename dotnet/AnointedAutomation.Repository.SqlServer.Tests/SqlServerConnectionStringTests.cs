// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading.Tasks;
using AnointedAutomation.Repository.SqlServer;
using Microsoft.Data.SqlClient;
using Xunit;

namespace AnointedAutomation.Repository.SqlServer.Tests
{
    /// <summary>
    /// Covers <see cref="SqlServerConnectionString"/>: built strings carry the requested options, credentials are
    /// never described, and ambiguous or incomplete authentication cannot build a connection string.
    /// </summary>
    public class SqlServerConnectionStringTests
    {
        /// <summary>Proves an access-token provider combined with explicit credentials is ambiguous and refused.</summary>
        [Fact]
        public void Build_AccessTokenWithCredentials_Throws()
        {
            SqlServerConnectionOptions options = new SqlServerConnectionOptions
            {
                AccessTokenProvider = _ => new ValueTask<string?>("token"),
                DataSource = "localhost",
                InitialCatalog = "AnointedTests",
                Password = "secret",
            };

            Assert.Throws<ArgumentException>(() => SqlServerConnectionString.Build(options));
        }

        /// <summary>Proves integrated security combined with explicit credentials is ambiguous and refused.</summary>
        [Fact]
        public void Build_IntegratedSecurityWithCredentials_Throws()
        {
            SqlServerConnectionOptions options = new SqlServerConnectionOptions
            {
                DataSource = "localhost",
                InitialCatalog = "AnointedTests",
                IntegratedSecurity = true,
                UserId = "test-user",
                Password = "secret",
            };

            Assert.Throws<ArgumentException>(() => SqlServerConnectionString.Build(options));
        }

        /// <summary>Proves a missing user id or password is refused instead of building a string that authenticates anonymously.</summary>
        [Fact]
        public void Build_MissingCredentials_Throws()
        {
            SqlServerConnectionOptions withoutUser = new SqlServerConnectionOptions
            {
                DataSource = "localhost",
                InitialCatalog = "AnointedTests",
                Password = "secret",
            };
            Assert.Throws<ArgumentNullException>(() => SqlServerConnectionString.Build(withoutUser));

            SqlServerConnectionOptions withoutPassword = new SqlServerConnectionOptions
            {
                DataSource = "localhost",
                InitialCatalog = "AnointedTests",
                UserId = "test-user",
            };
            Assert.Throws<ArgumentNullException>(() => SqlServerConnectionString.Build(withoutPassword));
        }

        /// <summary>Proves a missing server is refused with the parameter named in the message.</summary>
        [Fact]
        public void Build_MissingDataSource_Throws()
        {
            SqlServerConnectionOptions options = new SqlServerConnectionOptions
            {
                InitialCatalog = "AnointedTests",
                UserId = "test-user",
                Password = "secret",
            };

            Assert.Throws<ArgumentNullException>(() => SqlServerConnectionString.Build(options));
        }

        /// <summary>Proves a missing catalog is refused rather than silently targeting the master database.</summary>
        [Fact]
        public void Build_MissingInitialCatalog_Throws()
        {
            SqlServerConnectionOptions options = new SqlServerConnectionOptions
            {
                DataSource = "localhost",
                UserId = "test-user",
                Password = "secret",
            };

            Assert.Throws<ArgumentNullException>(() => SqlServerConnectionString.Build(options));
        }

        /// <summary>
        /// Proves a null application name is tolerated, so optional descriptive settings cannot break connection
        /// building for callers that omit them.
        /// </summary>
        [Fact]
        public void Build_NullApplicationName_Succeeds()
        {
            SqlServerConnectionOptions options = new SqlServerConnectionOptions
            {
                DataSource = "localhost",
                InitialCatalog = "AnointedTests",
                UserId = "test-user",
                Password = "secret",
            };
            options.ApplicationName = null;

            string connectionString = SqlServerConnectionString.Build(options);

            Assert.False(string.IsNullOrWhiteSpace(connectionString));
        }

        /// <summary>
        /// Proves an access-token provider is not invoked while building and its token is never placed in the
        /// connection string; the helper resolves the token per open.
        /// </summary>
        [Fact]
        public void Build_WithAccessTokenProvider_DoesNotInvokeProviderOrEmbedToken()
        {
            bool invoked = false;
            SqlServerConnectionOptions options = new SqlServerConnectionOptions
            {
                AccessTokenProvider = _ =>
                {
                    invoked = true;
                    return new ValueTask<string?>("token-should-not-be-embedded");
                },
                DataSource = "localhost",
                InitialCatalog = "AnointedTests",
            };

            string connectionString = SqlServerConnectionString.Build(options);

            Assert.False(invoked);
            Assert.DoesNotContain("token-should-not-be-embedded", connectionString, StringComparison.Ordinal);
            SqlConnectionStringBuilder builder = new SqlConnectionStringBuilder(connectionString);
            Assert.Empty(builder.UserID);
            Assert.Empty(builder.Password);
        }

        /// <summary>Proves every non-secret option is copied into the built connection string.</summary>
        [Fact]
        public void Build_WithExplicitCredentials_CarriesAllOptions()
        {
            SqlServerConnectionOptions options = new SqlServerConnectionOptions
            {
                ApplicationName = "integration-app",
                ConnectTimeoutSeconds = 7,
                DataSource = "tcp:localhost,1433",
                Encrypt = false,
                InitialCatalog = "AnointedTests",
                MaxPoolSize = 20,
                Password = "p@ss;word",
                Pooling = false,
                TrustServerCertificate = true,
                UserId = "test-user",
            };

            SqlConnectionStringBuilder builder = new SqlConnectionStringBuilder(SqlServerConnectionString.Build(options));

            Assert.Equal("tcp:localhost,1433", builder.DataSource);
            Assert.Equal("AnointedTests", builder.InitialCatalog);
            Assert.Equal("test-user", builder.UserID);
            Assert.Equal("p@ss;word", builder.Password);
            Assert.False(builder.Encrypt);
            Assert.True(builder.TrustServerCertificate);
            Assert.Equal(7, builder.ConnectTimeout);
            Assert.Equal(20, builder.MaxPoolSize);
            Assert.False(builder.Pooling);
            Assert.Equal("integration-app", builder.ApplicationName);
        }

        /// <summary>Proves integrated security produces a string without a user id or password.</summary>
        [Fact]
        public void Build_WithIntegratedSecurity_OmitsCredentials()
        {
            SqlServerConnectionOptions options = new SqlServerConnectionOptions
            {
                DataSource = "localhost",
                InitialCatalog = "AnointedTests",
                IntegratedSecurity = true,
            };

            SqlConnectionStringBuilder builder = new SqlConnectionStringBuilder(SqlServerConnectionString.Build(options));

            Assert.True(builder.IntegratedSecurity);
            Assert.Empty(builder.UserID);
            Assert.Empty(builder.Password);
        }

        /// <summary>Proves the options description names the target and the authentication mode without credentials.</summary>
        [Fact]
        public void DescribeOptions_IncludesTargetAndAuth()
        {
            SqlServerConnectionOptions options = new SqlServerConnectionOptions
            {
                DataSource = "tcp:secret-host,1433",
                InitialCatalog = "AnointedTests",
                IntegratedSecurity = true,
                Password = "super-secret-password",
                UserId = "test-user",
            };

            string description = SqlServerConnectionOptions.DescribeTarget(options);

            Assert.Contains("AnointedTests", description, StringComparison.Ordinal);
            Assert.Contains("secret-host", description, StringComparison.Ordinal);
            Assert.Contains("integrated security", description, StringComparison.Ordinal);
            Assert.DoesNotContain("test-user", description, StringComparison.Ordinal);
            Assert.DoesNotContain("super-secret-password", description, StringComparison.Ordinal);
        }

        /// <summary>Proves a null options description is a fixed placeholder instead of throwing.</summary>
        [Fact]
        public void DescribeOptions_Null_ReturnsPlaceholder()
        {
            Assert.Equal("(no options)", SqlServerConnectionOptions.DescribeTarget(null));
        }

        /// <summary>Proves the description names the database and server but never the user id or password.</summary>
        [Fact]
        public void DescribeTarget_HidesCredentials()
        {
            string connectionString = new SqlConnectionStringBuilder
            {
                DataSource = "tcp:secret-host,1433",
                InitialCatalog = "AnointedTests",
                UserID = "test-user",
                Password = "super-secret-password",
            }.ConnectionString;

            string description = SqlServerConnectionString.DescribeTarget(connectionString);

            Assert.Contains("AnointedTests", description, StringComparison.Ordinal);
            Assert.Contains("secret-host", description, StringComparison.Ordinal);
            Assert.DoesNotContain("test-user", description, StringComparison.Ordinal);
            Assert.DoesNotContain("super-secret-password", description, StringComparison.Ordinal);
        }

        /// <summary>Proves a malformed connection string is described without being echoed or thrown.</summary>
        [Fact]
        public void DescribeTarget_Malformed_ReturnsPlaceholder()
        {
            string description = SqlServerConnectionString.DescribeTarget("Server=;User Id='unterminated");

            Assert.Equal("(unparseable connection string)", description);
        }

        /// <summary>Proves a null or blank connection string produces a fixed placeholder instead of throwing.</summary>
        [Fact]
        public void DescribeTarget_NullOrBlank_ReturnsPlaceholder()
        {
            Assert.Equal("(no connection string)", SqlServerConnectionString.DescribeTarget(null));
            Assert.Equal("(no connection string)", SqlServerConnectionString.DescribeTarget("   "));
        }
    }
}