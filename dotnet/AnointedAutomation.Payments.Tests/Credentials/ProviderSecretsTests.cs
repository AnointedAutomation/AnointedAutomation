// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Payments.Credentials;
using Xunit;

namespace AnointedAutomation.Payments.Tests.Credentials
{
    /// <summary>
    /// Proves ProviderSecrets redacts values from string output and fails clearly when a named secret is missing.
    /// </summary>
    public class ProviderSecretsTests
    {
        /// <summary>
        /// Proves Get on a missing name throws KeyNotFoundException naming only the requested key.
        /// </summary>
        [Fact]
        public void Get_MissingName_ThrowsNamingKeyOnly()
        {
            ProviderSecrets secrets = new ProviderSecrets(new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "apiKey", "sk_live_SUPERSECRET" }
            });

            KeyNotFoundException ex = Assert.Throws<KeyNotFoundException>(() => secrets.Get("missingKey"));

            Assert.Contains("missingKey", ex.Message);
            Assert.DoesNotContain("sk_live_SUPERSECRET", ex.Message);
        }

        /// <summary>
        /// Proves ToString never contains any secret value.
        /// </summary>
        [Fact]
        public void ToString_NeverContainsAnySecretValue()
        {
            ProviderSecrets secrets = new ProviderSecrets(new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "apiKey", "sk_live_SUPERSECRET" },
                { "webhookSecret", "whsec_ALSOSECRET" }
            });

            string text = secrets.ToString();

            Assert.Equal("ProviderSecrets(redacted)", text);
            Assert.DoesNotContain("sk_live_SUPERSECRET", text);
            Assert.DoesNotContain("whsec_ALSOSECRET", text);
        }
    }
}

