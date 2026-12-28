// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.ETL.Tests
{
    /// <summary>Tests for the separate read and write identity probe.</summary>
    public sealed class ConnectionIdentityTests
    {
        /// <summary>Proves the probe stops on a canceled token before resolving any credential.</summary>
        [Fact]
        public async Task Probe_Cancellation_IsHonored()
        {
            ConnectionProfile profile = CreateProfile();
            using (InMemoryCredentialProvider source = new InMemoryCredentialProvider("source-keychain"))
            using (InMemoryCredentialProvider destination = new InMemoryCredentialProvider("destination-keychain"))
            {
                source.AddSecret("read", "read-secret");
                destination.AddSecret("write", "write-secret");
                FakeInspector inspector = new FakeInspector((p, role, secret) => new CredentialIdentityInfo("reader", true, false));
                ConnectionIdentityProbe probe = new ConnectionIdentityProbe(source, destination, inspector);
                using (CancellationTokenSource sourceToken = new CancellationTokenSource())
                {
                    await sourceToken.CancelAsync();
                    await Assert.ThrowsAsync<OperationCanceledException>(async () => await probe.ProbeAsync(profile, sourceToken.Token));
                }

                Assert.Equal(0, inspector.CallCount);
            }
        }

        /// <summary>Proves the probe rejects a read identity that can write, a write identity that cannot write, and a shared read/write identity.</summary>
        [Fact]
        public async Task Probe_RejectsPrivilegeMismatch_AndSharedIdentity()
        {
            ConnectionProfile profile = CreateProfile();
            using (InMemoryCredentialProvider source = new InMemoryCredentialProvider("source-keychain"))
            using (InMemoryCredentialProvider destination = new InMemoryCredentialProvider("destination-keychain"))
            {
                source.AddSecret("read", "read-secret");
                destination.AddSecret("write", "write-secret");

                FakeInspector readCanWrite = new FakeInspector((p, role, secret) =>
                    role == CredentialRole.Read ? new CredentialIdentityInfo("reader", true, true) : new CredentialIdentityInfo("writer", true, true));
                ConnectionIdentityProbe probe = new ConnectionIdentityProbe(source, destination, readCanWrite);
                CredentialProbeException readMismatch = await Assert.ThrowsAsync<CredentialProbeException>(async () => await probe.ProbeAsync(profile, CancellationToken.None));
                Assert.True(readMismatch.Message.Contains("can write", StringComparison.Ordinal));

                FakeInspector readCannotRead = new FakeInspector((p, role, secret) =>
                    role == CredentialRole.Read ? new CredentialIdentityInfo("reader", false, false) : new CredentialIdentityInfo("writer", true, true));
                probe = new ConnectionIdentityProbe(source, destination, readCannotRead);
                CredentialProbeException readFail = await Assert.ThrowsAsync<CredentialProbeException>(async () => await probe.ProbeAsync(profile, CancellationToken.None));
                Assert.True(readFail.Message.Contains("cannot read", StringComparison.Ordinal));

                FakeInspector writeCannotWrite = new FakeInspector((p, role, secret) =>
                    role == CredentialRole.Read ? new CredentialIdentityInfo("reader", true, false) : new CredentialIdentityInfo("writer", false, false));
                probe = new ConnectionIdentityProbe(source, destination, writeCannotWrite);
                CredentialProbeException writeFail = await Assert.ThrowsAsync<CredentialProbeException>(async () => await probe.ProbeAsync(profile, CancellationToken.None));
                Assert.True(writeFail.Message.Contains("cannot write", StringComparison.Ordinal));

                FakeInspector shared = new FakeInspector((p, role, secret) =>
                    role == CredentialRole.Read ? new CredentialIdentityInfo("same-user", true, false) : new CredentialIdentityInfo("same-user", true, true));
                probe = new ConnectionIdentityProbe(source, destination, shared);
                CredentialProbeException sharedIdentity = await Assert.ThrowsAsync<CredentialProbeException>(async () => await probe.ProbeAsync(profile, CancellationToken.None));
                Assert.True(sharedIdentity.Message.Contains("same identity", StringComparison.Ordinal));
            }
        }

        /// <summary>Proves probe exceptions redact secrets and DSN passwords from the inspector error text.</summary>
        [Fact]
        public async Task Probe_RedactsSecretsFromExceptions()
        {
            ConnectionProfile profile = CreateProfile();
            using (InMemoryCredentialProvider source = new InMemoryCredentialProvider("source-keychain"))
            using (InMemoryCredentialProvider destination = new InMemoryCredentialProvider("destination-keychain"))
            {
                source.AddSecret("read", "s3cr3t");
                destination.AddSecret("write", "write-secret");
                FakeInspector inspector = new FakeInspector((p, role, secret) =>
                {
                    throw new InvalidOperationException("login failed for Host=db;Password=topsecret;Secret=other using " + secret);
                });
                ConnectionIdentityProbe probe = new ConnectionIdentityProbe(source, destination, inspector);
                CredentialProbeException failure = await Assert.ThrowsAsync<CredentialProbeException>(async () => await probe.ProbeAsync(profile, CancellationToken.None));
                Assert.False(failure.Message.Contains("topsecret", StringComparison.Ordinal));
                Assert.False(failure.Message.Contains("other", StringComparison.Ordinal));
                Assert.False(failure.Message.Contains("s3cr3t", StringComparison.Ordinal));
                Assert.True(failure.Message.Contains("*****", StringComparison.Ordinal));
                Assert.Null(failure.InnerException);
            }
        }

        /// <summary>Proves cancellation raised by the inspector propagates as OperationCanceledException, not CredentialProbeException.</summary>
        [Fact]
        public async Task Probe_CancellationDuringInspect_Propagates()
        {
            ConnectionProfile profile = CreateProfile();
            using (InMemoryCredentialProvider source = new InMemoryCredentialProvider("source-keychain"))
            using (InMemoryCredentialProvider destination = new InMemoryCredentialProvider("destination-keychain"))
            {
                source.AddSecret("read", "read-secret");
                destination.AddSecret("write", "write-secret");
                FakeInspector inspector = new FakeInspector((p, role, secret) =>
                {
                    throw new OperationCanceledException("The probe was cancelled.");
                });
                ConnectionIdentityProbe probe = new ConnectionIdentityProbe(source, destination, inspector);
                await Assert.ThrowsAsync<OperationCanceledException>(async () => await probe.ProbeAsync(profile, CancellationToken.None));
            }
        }

        /// <summary>Proves the probe resolves read and write credentials from separate providers in order and fails when a reference names the wrong provider.</summary>
        [Fact]
        public async Task Probe_UsesSeparateProvidersAndIsolation()
        {
            ConnectionProfile profile = CreateProfile();
            using (InMemoryCredentialProvider source = new InMemoryCredentialProvider("source-keychain"))
            using (InMemoryCredentialProvider destination = new InMemoryCredentialProvider("destination-keychain"))
            {
                source.AddSecret("read", "read-secret");
                destination.AddSecret("write", "write-secret");
                List<CredentialRole> roles = new List<CredentialRole>();
                FakeInspector inspector = new FakeInspector((p, role, secret) =>
                {
                    roles.Add(role);
                    if (role == CredentialRole.Read)
                    {
                        return new CredentialIdentityInfo("reader", true, false);
                    }

                    return new CredentialIdentityInfo("writer", true, true);
                });
                ConnectionIdentityProbe probe = new ConnectionIdentityProbe(source, destination, inspector);
                IdentityProbeResult result = await probe.ProbeAsync(profile, CancellationToken.None);
                Assert.Equal("reader", result.ReadIdentity);
                Assert.Equal("writer", result.WriteIdentity);
                Assert.Equal(2, roles.Count);
                Assert.Equal(CredentialRole.Read, roles[0]);
                Assert.Equal(CredentialRole.Write, roles[1]);

                ConnectionProfile crossed = new ConnectionProfile(
                    "sql",
                    "db.example.com",
                    5432,
                    "app",
                    new TrustPolicy(true, false),
                    new CredentialRef("destination-keychain", "write"),
                    new CredentialRef("source-keychain", "read"));
                CredentialProbeException isolation = await Assert.ThrowsAsync<CredentialProbeException>(async () => await probe.ProbeAsync(crossed, CancellationToken.None));
                Assert.True(isolation.Message.Contains("destination-keychain", StringComparison.Ordinal));
            }
        }

        private static ConnectionProfile CreateProfile()
        {
            CredentialRef read = new CredentialRef("source-keychain", "read");
            CredentialRef write = new CredentialRef("destination-keychain", "write");
            return new ConnectionProfile("sql", "db.example.com", 5432, "app", new TrustPolicy(true, false), read, write);
        }

        private sealed class FakeInspector : ICredentialIdentityInspector
        {
            private readonly Func<ConnectionProfile, CredentialRole, string, CredentialIdentityInfo> _inspect;
            private int _callCount;

            public FakeInspector(Func<ConnectionProfile, CredentialRole, string, CredentialIdentityInfo> inspect)
            {
                _inspect = inspect;
            }

            public int CallCount
            {
                get { return _callCount; }
            }

            public Task<CredentialIdentityInfo> InspectAsync(ConnectionProfile profile, CredentialRole role, string secret, CancellationToken cancellationToken = default)
            {
                cancellationToken.ThrowIfCancellationRequested();
                _callCount++;
                return Task.FromResult(_inspect(profile, role, secret));
            }
        }
    }
}
