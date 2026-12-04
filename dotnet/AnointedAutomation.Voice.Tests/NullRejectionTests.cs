// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
// Unit tests for the arguments that the nullable-enabled API rejects up front.

using System;
using System.Security.Cryptography.X509Certificates;
using AnointedAutomation.Voice;
using Xunit;

namespace AnointedAutomation.Voice.Tests
{
    public class NullRejectionTests
    {
        [Fact]
        public void VoiceRegistry_RejectsNullOptionsMetricsAndClock()
        {
            Assert.Throws<ArgumentNullException>(() => new VoiceRegistry(NullArgument.Of<VoiceServerOptions>(), new VoiceMetrics(), () => 0L));
            Assert.Throws<ArgumentNullException>(() => new VoiceRegistry(new VoiceServerOptions(), NullArgument.Of<VoiceMetrics>(), () => 0L));
            Assert.Throws<ArgumentNullException>(() => new VoiceRegistry(new VoiceServerOptions(), new VoiceMetrics(), NullArgument.Of<Func<long>>()));
        }

        [Fact]
        public void VoiceServer_RejectsNullOptionsCertificateAndValidator()
        {
            byte[] secret = new byte[32];
            VoiceTokenValidator validator = new VoiceTokenValidator(secret);
            Assert.Throws<ArgumentNullException>(() => new VoiceServer(NullArgument.Of<VoiceServerOptions>(), NullArgument.Of<X509Certificate2>(), validator, secret));
            Assert.Throws<ArgumentNullException>(() => new VoiceServer(new VoiceServerOptions(), NullArgument.Of<X509Certificate2>(), validator, secret));
            Assert.Throws<ArgumentNullException>(() => new VoiceServer(new VoiceServerOptions(), NullArgument.Of<X509Certificate2>(), NullArgument.Of<VoiceTokenValidator>(), secret));
        }

        [Fact]
        public void TokenIssuerAndValidator_RejectNullSecret()
        {
            Assert.Throws<ArgumentException>(() => new VoiceTokenIssuer(NullArgument.Of<byte[]>()));
            Assert.Throws<ArgumentException>(() => new VoiceTokenValidator(NullArgument.Of<byte[]>()));
        }
    }
}
