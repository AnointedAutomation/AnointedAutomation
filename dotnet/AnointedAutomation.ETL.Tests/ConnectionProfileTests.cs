// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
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

            string dsn = profile.BuildDsn("s3cr3t-value");
            Assert.True(dsn.Contains("Password=s3cr3t-value", StringComparison.Ordinal));
            string redacted = ConnectionStringRedactor.Redact(dsn);
            Assert.False(redacted.Contains("s3cr3t-value", StringComparison.Ordinal));
            Assert.True(redacted.Contains("Password=*****", StringComparison.Ordinal));
            string endpoint = profile.ToRedactedString();
            Assert.False(endpoint.Contains("s3cr3t-value", StringComparison.Ordinal));
            Assert.True(endpoint.Contains("db.example.com:5432", StringComparison.Ordinal));
            Assert.Throws<ArgumentException>(() => profile.BuildDsn(" "));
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

        /// <summary>Proves invalid certificates are accepted only when TLS is required and the policy allows it.</summary>
        [Fact]
        public void TrustPolicy_AllowsInvalidCertificate_AndAllowedNames()
        {
            using (X509Certificate2 certificate = CreateCertificate("db.example.com", DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(30)))
            {
                TrustPolicy allowing = new TrustPolicy(true, true);
                allowing.ValidateCertificate(certificate, "wrong.example.com");

                TrustPolicy listed = new TrustPolicy(true, false, "db.example.com");
                listed.ValidateCertificate(certificate, "other.example.com");

                TrustPolicy unlisted = new TrustPolicy(true, false, "other.example.com");
                Assert.Throws<TlsCertificateValidationException>(() => unlisted.ValidateCertificate(certificate, "other.example.com"));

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

        /// <summary>Proves certificate validation fails for a wrong subject or expired certificate and passes for a matching host.</summary>
        [Fact]
        public void TrustPolicy_ValidateCertificate_ChecksTlsAndHost()
        {
            TrustPolicy policy = new TrustPolicy(true, false);
            using (X509Certificate2 valid = CreateCertificate("db.example.com", DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(30)))
            {
                policy.ValidateCertificate(valid, "db.example.com");
                Assert.Throws<TlsCertificateValidationException>(() => policy.ValidateCertificate(valid, "wrong.example.com"));
            }

            using (X509Certificate2 expired = CreateCertificate("db.example.com", DateTimeOffset.UtcNow.AddDays(-10), DateTimeOffset.UtcNow.AddDays(-1)))
            {
                Assert.Throws<TlsCertificateValidationException>(() => policy.ValidateCertificate(expired, "db.example.com"));
            }

            Assert.Throws<ArgumentNullException>("certificate", () => policy.ValidateCertificate(null!, "db.example.com"));
            Assert.Throws<ArgumentException>("host", () => policy.ValidateCertificate(CreateCertificate("db.example.com", DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1)), " "));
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
    }
}
