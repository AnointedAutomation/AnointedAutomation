// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Enums;
using AnointedAutomation.Logging;
using AnointedAutomation.Payments.Credentials;
using Xunit;

namespace AnointedAutomation.Payments.Tests.Credentials
{
    /// <summary>
    /// Proves credential open failures are logged with record identity but never with secrets or key bytes.
    /// </summary>
    public class ProviderCredentialLoggingTests
    {
        private static readonly DateTime Now = new DateTime(2026, 1, 15, 12, 0, 0, DateTimeKind.Utc);

        /// <summary>
        /// Proves an open failure logs the credential id but no secret value and no key bytes.
        /// </summary>
        [Fact]
        public void Logging_OpenFailure_LogContainsIdButNoSecretOrKeyBytes()
        {
            byte[] key = new byte[32];
            for (int i = 0; i < key.Length; i++)
            {
                key[i] = (byte)(20 + i);
            }

            ProviderCredentialSealer sealer = new ProviderCredentialSealer(new Dictionary<int, byte[]> { { 1, key } }, 1);
            ProviderCredentialSet set = sealer.Seal(
                "cred-log-1",
                PaymentProvider.Stripe,
                "owner-log",
                PaymentMode.Live,
                new Dictionary<string, string>(StringComparer.Ordinal) { { "apiKey", "sk_live_MUST_NOT_APPEAR" } },
                new Dictionary<string, string>(StringComparer.Ordinal),
                Now);

            byte[] tampered = new byte[set.SealedSecrets.Length];
            Buffer.BlockCopy(set.SealedSecrets, 0, tampered, 0, tampered.Length);
            tampered[0] = (byte)(tampered[0] ^ 0xFF);
            ProviderCredentialSet broken = new ProviderCredentialSet(
                set.Id,
                set.Provider,
                set.OwnerId,
                set.Mode,
                set.Active,
                set.KeyVersion,
                set.Nonce,
                tampered,
                set.PublicSettings,
                set.CreatedAtUtc,
                set.RotatedAtUtc);

            List<LogMessage> captured = new List<LogMessage>();
            LogMessage.LogAddedEventHandler handler = delegate (object sender, LogMessageEventArgs e)
            {
                captured.Add(e.Log);
            };
            LogMessage.LogAdded += handler;
            try
            {
                Assert.Throws<CredentialOpenException>(() => sealer.Open(broken));
            }
            finally
            {
                LogMessage.LogAdded -= handler;
            }

            Assert.Contains(captured, m => m.Message != null && m.Message.Contains("cred-log-1", StringComparison.Ordinal));
            foreach (LogMessage message in captured)
            {
                if (message.Message == null)
                {
                    throw new InvalidOperationException("A captured log message had no message text.");
                }

                string text = message.Message;
                Assert.DoesNotContain("sk_live_MUST_NOT_APPEAR", text, StringComparison.Ordinal);
                Assert.DoesNotContain("20, 21, 22", text, StringComparison.Ordinal);
                Assert.DoesNotContain(Convert.ToBase64String(key), text, StringComparison.Ordinal);
            }
        }
    }
}
