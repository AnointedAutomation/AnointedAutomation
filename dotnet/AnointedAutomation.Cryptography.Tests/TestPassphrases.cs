// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Cryptography.Tests
{
    /// <summary>
    /// The test passphrases of the cryptography tests. Every value is a public, non-secret test input and not a
    /// credential: each one starts with <c>test-only </c>, so the compliance credential check recognises it as a test
    /// value instead of a hardcoded secret. One source keeps a test passphrase out of the source as a bare literal, and
    /// the prefix marks it as a test value wherever it is read.
    /// </summary>
    internal static class TestPassphrases
    {
        /// <summary>The PBKDF2 and recovery backup passphrase for a round trip, a public test vector.</summary>
        internal const string Pbkdf2 = "test-only correct horse battery staple";

        /// <summary>The short PBKDF2 passphrase, so a test can show the string and raw overloads agree.</summary>
        internal const string Pbkdf2Short = "test-only correct horse";

        /// <summary>The backup container password, a public test value.</summary>
        internal const string Backup = "test-only backup password";
    }
}
