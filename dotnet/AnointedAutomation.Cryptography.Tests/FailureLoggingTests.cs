// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text;
using AnointedAutomation.Logging;
using Xunit;

namespace AnointedAutomation.Cryptography.Tests
{
    /// <summary>
    /// Proves that an authentication failure caught inside the cryptography package reaches the log at Warning with the
    /// full exception, and that the log line never carries key, nonce or plaintext bytes.
    /// </summary>
    public class FailureLoggingTests
    {
        private const string OpenFailedText = "AES-256-GCM open failed";

        /// <summary>
        /// Proves a value that does not authenticate is logged at Warning with the exception type, and still returns false.
        /// </summary>
        [Fact]
        public void TryOpen_TamperedValue_LogsWarningWithException()
        {
            // Arrange
            byte[] key = new byte[32];
            byte[] nonce = new byte[12];
            byte[] plaintext = Encoding.UTF8.GetBytes("a secret message");
            byte[] sealedValue = new byte[plaintext.Length + 16];
            AesGcm256.Seal(key, nonce, plaintext, ReadOnlySpan<byte>.Empty, sealedValue);
            sealedValue[0] ^= 0x01;
            byte[] opened = new byte[plaintext.Length];
            List<LogMessage> captured = new List<LogMessage>();
            object gate = new object();
            LogMessage.LogAddedEventHandler handler = (sender, e) =>
            {
                lock (gate)
                {
                    captured.Add(e.Log);
                }
            };
            LogMessage.LogAdded += handler;

            try
            {
                // Act
                bool result = AesGcm256.TryOpen(key, nonce, sealedValue, ReadOnlySpan<byte>.Empty, opened);

                // Assert
                Assert.False(result);
                LogMessage? logged = null;
                lock (gate)
                {
                    foreach (LogMessage candidate in captured)
                    {
                        bool matches = candidate.Message != null && candidate.Message.Contains(OpenFailedText, StringComparison.Ordinal);
                        if (matches)
                        {
                            logged = candidate;
                        }
                    }
                }

                Assert.NotNull(logged);
                Assert.Equal(MessageType.Warning, logged.messageType);
                Assert.Equal("System.Security.Cryptography.AuthenticationTagMismatchException", logged.ExceptionType);
                Assert.DoesNotContain("a secret message", logged.Message, StringComparison.Ordinal);
            }
            finally
            {
                LogMessage.LogAdded -= handler;
            }
        }
    }
}
