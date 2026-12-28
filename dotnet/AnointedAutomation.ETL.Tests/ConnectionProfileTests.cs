// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Data.Common;
using System.Reflection;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using Xunit;

namespace AnointedAutomation.ETL.Tests
{
    /// <summary>Tests for connection profiles, opaque credential references, trust policy and redaction.</summary>
    public sealed class ConnectionProfileTests
    {
        /// <summary>Proves a built DSN never leaks the secret after redaction and the redacted endpoint names no secret.</summary>
        [Fact]
        public void ConnectionProfile_BuildDsn_RedactedNoSecret()
        {
            CredentialRef read = new CredentialRef("source-keychain", "read");
            CredentialRef write = new CredentialRef("destination-keychain", "write");
            ConnectionProfile profile = new ConnectionProfile("sql", "db.example.com", 5432, "app", new TrustPolicy(true, false), read, write);

            string dsn = profile.BuildDsn(CredentialRole.Write, "appuser", "s3cr3t-value");
            Assert.True(dsn.Contains("Username=appuser", StringComparison.Ordinal));
            Assert.True(dsn.Contains("Password=s3cr3t-value", StringComparison.Ordinal));
            string redacted = ConnectionStringRedactor.Redact(dsn);
            Assert.False(redacted.Contains("s3cr3t-value", StringComparison.Ordinal));
            Assert.True(redacted.Contains("Password=*****", StringComparison.Ordinal));
            string endpoint = profile.ToRedactedString();
            Assert.False(endpoint.Contains("s3cr3t-value", StringComparison.Ordinal));
            Assert.True(endpoint.Contains("db.example.com:5432", StringComparison.Ordinal));

            string readDsn = profile.BuildDsn(CredentialRole.Read, "reader", "read-secret");
            DbConnectionStringBuilder readBuilder = new DbConnectionStringBuilder();
            readBuilder.ConnectionString = readDsn;
            Assert.Equal("reader", readBuilder["Username"]);
            Assert.Equal("read-secret", readBuilder["Password"]);
            Assert.Throws<ArgumentException>("role", () => profile.BuildDsn(CredentialRole.Unknown, "appuser", "s3cr3t-value"));
            Assert.Throws<ArgumentException>("username", () => profile.BuildDsn(CredentialRole.Write, " ", "s3cr3t-value"));
            Assert.Throws<ArgumentException>("username", () => profile.BuildDsn(CredentialRole.Write, "bad;name", "s3cr3t-value"));
            Assert.Throws<ArgumentException>("secret", () => profile.BuildDsn(CredentialRole.Write, "appuser", " "));
        }

        /// <summary>Proves a secret containing ';', '=' or quotes cannot add or override DSN keys.</summary>
        [Fact]
        public void ConnectionProfile_BuildDsn_EscapesSecretValues()
        {
            CredentialRef read = new CredentialRef("source-keychain", "read");
            CredentialRef write = new CredentialRef("destination-keychain", "write");
            ConnectionProfile profile = new ConnectionProfile("sql", "db.example.com", 5432, "app", new TrustPolicy(true, false), read, write);

            string[] secrets = new string[] { "x;SSL=false", "pa=ss;word", "quo\"te;x" };
            for (int i = 0; i < secrets.Length; i++)
            {
                string dsn = profile.BuildDsn(CredentialRole.Write, "appuser", secrets[i]);
                DbConnectionStringBuilder builder = new DbConnectionStringBuilder();
                builder.ConnectionString = dsn;
                Assert.Equal(secrets[i], builder["Password"]);
                Assert.Equal("true", builder["SSL"]);
                Assert.False(builder.ContainsKey("Team"), "An injected key must not appear in the DSN.");
                Assert.Equal("db.example.com", builder["Host"]);
                Assert.Equal("app", builder["Database"]);
                Assert.Equal("5432", builder["Port"]);
            }
        }

        /// <summary>Proves illegal provider names, hosts, ports and database paths fail fast with the parameter named.</summary>
        [Fact]
        public void ConnectionProfile_RejectsIllegalEndpointAndPath()
        {
            CredentialRef read = new CredentialRef("source-keychain", "read");
            CredentialRef write = new CredentialRef("destination-keychain", "write");
            TrustPolicy policy = new TrustPolicy(true, false);

            Assert.Throws<ArgumentException>("provider", () => new ConnectionProfile("sql db", "db.example.com", 5432, "app", policy, read, write));
            Assert.Throws<ArgumentException>("provider", () => new ConnectionProfile("sql;drop", "db.example.com", 5432, "app", policy, read, write));
            Assert.Throws<ArgumentException>("host", () => new ConnectionProfile("sql", "https://db.example.com", 5432, "app", policy, read, write));
            Assert.Throws<ArgumentException>("host", () => new ConnectionProfile("sql", "db.example.com/path", 5432, "app", policy, read, write));
            Assert.Throws<ArgumentException>("host", () => new ConnectionProfile("sql", "db example.com", 5432, "app", policy, read, write));
            Assert.Throws<ArgumentOutOfRangeException>("port", () => new ConnectionProfile("sql", "db.example.com", 0, "app", policy, read, write));
            Assert.Throws<ArgumentOutOfRangeException>("port", () => new ConnectionProfile("sql", "db.example.com", 65536, "app", policy, read, write));
            Assert.Throws<ArgumentException>("database", () => new ConnectionProfile("sql", "db.example.com", 5432, "../secret", policy, read, write));
            Assert.Throws<ArgumentException>("database", () => new ConnectionProfile("sql", "db.example.com", 5432, "app;drop", policy, read, write));

            ConnectionProfile valid = new ConnectionProfile("sql", "db.example.com", 5432, "app", policy, read, write);
            Assert.Equal("db.example.com", valid.Host);
            Assert.True(valid.TrustPolicy.RequireSsl);
        }

        /// <summary>Proves null trust policy and credential references fail fast with ArgumentNullException.</summary>
        [Fact]
        public void ConnectionProfile_RejectsMissingReferences()
        {
            CredentialRef read = new CredentialRef("source-keychain", "read");
            CredentialRef write = new CredentialRef("destination-keychain", "write");
            TrustPolicy policy = new TrustPolicy(true, false);

            Assert.Throws<ArgumentNullException>("trustPolicy", () => new ConnectionProfile("sql", "db.example.com", 5432, "app", null!, read, write));
            Assert.Throws<ArgumentNullException>("readCredentials", () => new ConnectionProfile("sql", "db.example.com", 5432, "app", policy, null!, write));
            Assert.Throws<ArgumentNullException>("writeCredentials", () => new ConnectionProfile("sql", "db.example.com", 5432, "app", policy, read, null!));
        }

        /// <summary>Proves DSN redaction masks key-value secrets and URI passwords while keeping safe fields.</summary>
        [Fact]
        public void ConnectionStringRedactor_MasksSecretsAndDsns()
        {
            string keyValue = ConnectionStringRedactor.Redact("Host=db;Password=topsecret;Pwd=other;User=app");
            Assert.False(keyValue.Contains("topsecret", StringComparison.Ordinal));
            Assert.False(keyValue.Contains("other", StringComparison.Ordinal));
            Assert.True(keyValue.Contains("Host=db", StringComparison.Ordinal));
            Assert.True(keyValue.Contains("User=app", StringComparison.Ordinal));

            string uri = ConnectionStringRedactor.Redact("sql://app:pa55word@db.example.com:5432/app");
            Assert.False(uri.Contains("pa55word", StringComparison.Ordinal));
            Assert.True(uri.Contains("*****", StringComparison.Ordinal));
            Assert.True(uri.Contains("db.example.com", StringComparison.Ordinal));

            string message = ConnectionStringRedactor.RedactSecret("login failed with s3cr3t", "s3cr3t");
            Assert.False(message.Contains("s3cr3t", StringComparison.Ordinal));
            Assert.True(message.Contains("*****", StringComparison.Ordinal));
            Assert.Throws<ArgumentNullException>(() => ConnectionStringRedactor.Redact(null!));
            Assert.Throws<ArgumentException>(() => ConnectionStringRedactor.RedactSecret("text", string.Empty));
        }

        /// <summary>Proves a URI password containing '@' is masked up to the last '@' before the path.</summary>
        [Fact]
        public void ConnectionStringRedactor_MasksUriPasswordWithAtSign()
        {
            string redacted = ConnectionStringRedactor.Redact("pg://user:p@ss@db.example.com:5432/app");
            Assert.False(redacted.Contains("p@ss", StringComparison.Ordinal));
            Assert.False(redacted.Contains("ss@", StringComparison.Ordinal));
            Assert.True(redacted.Contains("pg://user:*****@db.example.com:5432/app", StringComparison.Ordinal));
        }

        /// <summary>Proves a URI password containing '/', '?' or '#' is masked while the host and path stay readable.</summary>
        [Fact]
        public void ConnectionStringRedactor_MasksUriPasswordWithPathAndQueryCharacters()
        {
            string[] passwords = new string[] { "pa/ssword", "pa?ssword", "pa#ssword" };
            for (int i = 0; i < passwords.Length; i++)
            {
                string redacted = ConnectionStringRedactor.Redact("pg://user:" + passwords[i] + "@db.example.com:5432/app?ssl=false");
                Assert.False(redacted.Contains(passwords[i], StringComparison.Ordinal), "The password must not leak.");
                Assert.True(redacted.Contains("pg://user:*****@db.example.com:5432/app?ssl=false", StringComparison.Ordinal));
            }
        }

        /// <summary>Proves a key-value secret containing ';' is masked whether quoted or bare, up to the next known key.</summary>
        [Fact]
        public void ConnectionStringRedactor_MasksSecretsWithSemicolonsAndQuotes()
        {
            string bare = ConnectionStringRedactor.Redact("Host=db;Password=ab;cd;User=app");
            Assert.False(bare.Contains("ab", StringComparison.Ordinal));
            Assert.False(bare.Contains("cd", StringComparison.Ordinal));
            Assert.True(bare.Contains("Host=db", StringComparison.Ordinal));
            Assert.True(bare.Contains("User=app", StringComparison.Ordinal));

            string quoted = ConnectionStringRedactor.Redact("Host=db;Password=\"ab;cd\";User=app");
            Assert.False(quoted.Contains("ab", StringComparison.Ordinal));
            Assert.False(quoted.Contains("cd", StringComparison.Ordinal));
            Assert.True(quoted.Contains("Host=db", StringComparison.Ordinal));
            Assert.True(quoted.Contains("User=app", StringComparison.Ordinal));

            string injected = ConnectionStringRedactor.Redact("Host=db;Password=top;Team=abc;User=app");
            Assert.False(injected.Contains("top", StringComparison.Ordinal));
            Assert.False(injected.Contains("Team=abc", StringComparison.Ordinal));
            Assert.True(injected.Contains("Host=db", StringComparison.Ordinal));
            Assert.True(injected.Contains("User=app", StringComparison.Ordinal));
        }

        /// <summary>Proves CredentialRef holds only a provider id and key with no get-secret API, no implicit string cast, and masks ToString.</summary>
        [Fact]
        public void CredentialRef_IsOpaque_NoSecretAccessors()
        {
            Assert.Null(typeof(CredentialRef).GetMethod("GetValue", BindingFlags.Public | BindingFlags.Instance));
            MethodInfo[] staticMethods = typeof(CredentialRef).GetMethods(BindingFlags.Public | BindingFlags.Static);
            foreach (MethodInfo method in staticMethods)
            {
                Assert.False(string.Equals(method.Name, "op_Implicit", StringComparison.Ordinal));
            }

            CredentialRef reference = new CredentialRef("source-keychain", "migration-read");
            Assert.Equal("source-keychain", reference.ProviderId);
            Assert.Equal("migration-read", reference.Key);
            Assert.Equal("*****", reference.ToString());
            string json = JsonSerializer.Serialize(reference, new JsonSerializerOptions());
            Assert.True(json.Contains("source-keychain", StringComparison.Ordinal));
            Assert.False(json.Contains("password", StringComparison.OrdinalIgnoreCase));
            Assert.Throws<ArgumentException>("providerId", () => new CredentialRef(" ", "migration-read"));
            Assert.Throws<ArgumentException>("key", () => new CredentialRef("source-keychain", string.Empty));
        }

        /// <summary>Proves an invalid certificate is accepted only when TLS is required and the policy allows it, and a listed name passes with a trusted chain.</summary>
        [Fact]
        public void TrustPolicy_AllowsInvalidCertificate_AndAllowedNames()
        {
            CertificateBundle bundle = CreateCertificateChain("db.example.com", DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(30));
            using (bundle.Root)
            using (bundle.Leaf)
            {
                TrustPolicy allowing = new TrustPolicy(true, true);
                allowing.ValidateCertificate(bundle.Leaf, "wrong.example.com");

                TrustPolicy listed = CreateChainedPolicy(bundle.Root, "db.example.com");
                listed.ValidateCertificate(bundle.Leaf, "other.example.com");

                TrustPolicy unlisted = CreateChainedPolicy(bundle.Root, "other.example.com");
                Assert.Throws<TlsCertificateValidationException>(() => unlisted.ValidateCertificate(bundle.Leaf, "other.example.com"));

                Assert.Throws<ArgumentException>("allowInvalidCertificate", () => new TrustPolicy(false, true));
            }
        }

        /// <summary>Proves null subject names fail fast and the allowed name list is a read-only copy.</summary>
        [Fact]
        public void TrustPolicy_RejectsNullAndCopiesAllowedNames()
        {
            Assert.Throws<ArgumentNullException>("allowedSubjectNames", () => new TrustPolicy(true, false, null!));
            Assert.Throws<ArgumentException>("allowedSubjectNames", () => new TrustPolicy(true, false, " "));

            string[] names = new string[] { "db.example.com" };
            TrustPolicy policy = new TrustPolicy(true, false, names);
            names[0] = "mutated.example.com";
            Assert.Single(policy.AllowedSubjectNames);
            Assert.Equal("db.example.com", policy.AllowedSubjectNames[0]);
        }

        /// <summary>Proves a chained certificate passes for a matching host and fails for a wrong host name.</summary>
        [Fact]
        public void TrustPolicy_ValidateCertificate_ChecksHostName()
        {
            CertificateBundle bundle = CreateCertificateChain("db.example.com", DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(30));
            using (bundle.Root)
            using (bundle.Leaf)
            {
                TrustPolicy policy = CreateChainedPolicy(bundle.Root);
                policy.ValidateCertificate(bundle.Leaf, "db.example.com");
                Assert.Throws<TlsCertificateValidationException>(() => policy.ValidateCertificate(bundle.Leaf, "wrong.example.com"));
                Assert.Throws<ArgumentNullException>("certificate", () => policy.ValidateCertificate(null!, "db.example.com"));
                Assert.Throws<ArgumentException>("host", () => policy.ValidateCertificate(bundle.Leaf, " "));
            }
        }

        /// <summary>Proves a self-signed certificate with the right name and dates is rejected when invalid certificates are not allowed.</summary>
        [Fact]
        public void TrustPolicy_ValidateCertificate_RejectsSelfSigned()
        {
            using (X509Certificate2 selfSigned = CreateCertificate("db.example.com", DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(30)))
            {
                TrustPolicy policy = new TrustPolicy(true, false);
                TlsCertificateValidationException failure = Assert.Throws<TlsCertificateValidationException>(() => policy.ValidateCertificate(selfSigned, "db.example.com"));
                Assert.True(failure.Message.Contains("trusted root", StringComparison.Ordinal));
            }
        }

        /// <summary>Proves certificate expiry uses the injected clock, so a certificate expired at that clock fails and a valid one passes at the same clock.</summary>
        [Fact]
        public void TrustPolicy_ValidateCertificate_UsesInjectedClock()
        {
            DateTimeOffset notBefore = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
            DateTimeOffset notAfter = new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);
            CertificateBundle bundle = CreateCertificateChain("db.example.com", notBefore, notAfter);
            using (bundle.Root)
            using (bundle.Leaf)
            {
                FixedTimeProvider beforeExpiry = new FixedTimeProvider(new DateTimeOffset(2026, 3, 1, 0, 0, 0, TimeSpan.Zero));
                TrustPolicy validPolicy = new TrustPolicy(true, false, beforeExpiry, CreateChainPolicy(bundle.Root));
                validPolicy.ValidateCertificate(bundle.Leaf, "db.example.com");

                FixedTimeProvider afterExpiry = new FixedTimeProvider(new DateTimeOffset(2026, 7, 1, 0, 0, 0, TimeSpan.Zero));
                TrustPolicy expiredPolicy = new TrustPolicy(true, false, afterExpiry, CreateChainPolicy(bundle.Root));
                TlsCertificateValidationException failure = Assert.Throws<TlsCertificateValidationException>(() => expiredPolicy.ValidateCertificate(bundle.Leaf, "db.example.com"));
                Assert.True(failure.Message.Contains("expired", StringComparison.Ordinal));
            }
        }

        private static TrustPolicy CreateChainedPolicy(X509Certificate2 root, params string[] allowedNames)
        {
            return new TrustPolicy(true, false, TimeProvider.System, CreateChainPolicy(root), allowedNames);
        }

        private static X509ChainPolicy CreateChainPolicy(X509Certificate2 root)
        {
            X509ChainPolicy policy = new X509ChainPolicy();
            policy.TrustMode = X509ChainTrustMode.CustomRootTrust;
            policy.RevocationMode = X509RevocationMode.NoCheck;
            policy.CustomTrustStore.Add(root);
            return policy;
        }

        private static CertificateBundle CreateCertificateChain(string dnsName, DateTimeOffset notBefore, DateTimeOffset notAfter)
        {
            using (RSA rootKey = RSA.Create(2048))
            {
                CertificateRequest rootRequest = new CertificateRequest("CN=Test Root", rootKey, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
                rootRequest.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
                rootRequest.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign, true));
                X509Certificate2 root = rootRequest.CreateSelfSigned(notBefore.AddDays(-1), notAfter.AddDays(1));

                using (RSA leafKey = RSA.Create(2048))
                {
                    CertificateRequest leafRequest = new CertificateRequest("CN=" + dnsName, leafKey, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
                    SubjectAlternativeNameBuilder builder = new SubjectAlternativeNameBuilder();
                    builder.AddDnsName(dnsName);
                    leafRequest.CertificateExtensions.Add(builder.Build());
                    byte[] serial = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 };
                    using (X509Certificate2 issued = leafRequest.Create(root, notBefore, notAfter, serial))
                    {
                        return new CertificateBundle(root, issued.CopyWithPrivateKey(leafKey));
                    }
                }
            }
        }

        private static X509Certificate2 CreateCertificate(string dnsName, DateTimeOffset notBefore, DateTimeOffset notAfter)
        {
            using (RSA rsa = RSA.Create(2048))
            {
                CertificateRequest request = new CertificateRequest("CN=" + dnsName, rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
                SubjectAlternativeNameBuilder builder = new SubjectAlternativeNameBuilder();
                builder.AddDnsName(dnsName);
                request.CertificateExtensions.Add(builder.Build());
                return request.CreateSelfSigned(notBefore, notAfter);
            }
        }

        private sealed class CertificateBundle
        {
            public CertificateBundle(X509Certificate2 root, X509Certificate2 leaf)
            {
                Root = root;
                Leaf = leaf;
            }

            public X509Certificate2 Leaf { get; }

            public X509Certificate2 Root { get; }
        }

        private sealed class FixedTimeProvider : TimeProvider
        {
            private readonly DateTimeOffset _utcNow;

            public FixedTimeProvider(DateTimeOffset utcNow)
            {
                _utcNow = utcNow;
            }

            public override DateTimeOffset GetUtcNow()
            {
                return _utcNow;
            }
        }
    }
}
