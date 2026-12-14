// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Xunit;

namespace AnointedAutomation.Cryptography.Tests
{
    /// <summary>
    /// Proves the shared test passphrases carry the <c>test-only </c> prefix that marks them as public test values, so the
    /// compliance credential check reads them as test data and not as a secret.
    /// </summary>
    public class TestPassphrasesTests
    {
        /// <summary>
        /// Proves every shared test passphrase starts with the <c>test-only </c> prefix, which is the marker the
        /// compliance credential check accepts as a test value.
        /// </summary>
        [Fact]
        public void EveryPassphrase_StartsWithTestOnlyPrefix()
        {
            // Arrange
            string[] passphrases = new string[]
            {
                TestPassphrases.Pbkdf2,
                TestPassphrases.Pbkdf2Short,
                TestPassphrases.Backup
            };

            // Act and Assert
            for (int i = 0; i < passphrases.Length; i++)
            {
                Assert.StartsWith("test-only ", passphrases[i], StringComparison.Ordinal);
            }
        }
    }
}
