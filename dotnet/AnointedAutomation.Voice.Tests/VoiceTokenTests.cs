// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Voice;
using Xunit;

namespace AnointedAutomation.Voice.Tests
{

    public class VoiceTokenTests
    {
        private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_800_000_000);
        private static readonly byte[] Secret = Encoding.UTF8.GetBytes("0123456789abcdef0123456789abcdef");

        [Fact]
        public void ExpiredToken_IsRejected()
        {
            string token = new VoiceTokenIssuer(Secret).Issue("user-1", "room", Now, TimeSpan.FromMinutes(5));
            VoiceToken? claims;
            Assert.Equal(VoiceTokenError.Expired, new VoiceTokenValidator(Secret).Validate(token, Now.AddSeconds(300), out claims));
        }

        [Fact]
        public void FutureToken_IsNotYetValid()
        {
            string token = new VoiceTokenIssuer(Secret).Issue("user-1", "room", Now.AddMinutes(2), TimeSpan.FromMinutes(1));
            VoiceToken? claims;
            Assert.Equal(VoiceTokenError.NotYetValid, new VoiceTokenValidator(Secret).Validate(token, Now, out claims));
        }

        [Fact]
        public void Issuer_RefusesInvalidIds()
        {
            Assert.Throws<ArgumentException>(() => new VoiceTokenIssuer(Secret).Issue("bad|id", "r", Now, TimeSpan.FromMinutes(1)));
        }

        [Fact]
        public void Issuer_RefusesLifetimeOverFiveMinutes()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new VoiceTokenIssuer(Secret).Issue("u", "r", Now, TimeSpan.FromSeconds(301)));
        }

        [Theory]
        [InlineData("")]
        [InlineData("abc")]
        [InlineData("a.b.c")]
        [InlineData(".abc")]
        [InlineData("abc.")]
        [InlineData("!!!.???")]
        public void MalformedToken_IsRejectedWithoutThrowing(string token)
        {
            VoiceToken? claims;
            VoiceTokenError error = new VoiceTokenValidator(Secret).Validate(token, Now, out claims);
            Assert.NotEqual(VoiceTokenError.None, error);
            Assert.Null(claims);
        }

        [Fact]
        public void ShortSecret_FailsFast()
        {
            Assert.Throws<ArgumentException>(() => new VoiceTokenValidator(new byte[16]));
            Assert.Throws<ArgumentException>(() => new VoiceTokenIssuer(new byte[16]));
        }

        [Fact]
        public void TamperedPayload_IsBadSignature()
        {
            VoiceTokenIssuer issuer = new VoiceTokenIssuer(Secret);
            string a = issuer.Issue("user-1", "room", Now, TimeSpan.FromMinutes(1));
            string b = issuer.Issue("user-2", "room", Now, TimeSpan.FromMinutes(1));
            string forged = b.Substring(0, b.IndexOf('.')) + a.Substring(a.IndexOf('.'));
            VoiceToken? claims;
            Assert.Equal(VoiceTokenError.BadSignature, new VoiceTokenValidator(Secret).Validate(forged, Now, out claims));
        }

        [Fact]
        public void ValidToken_RoundTripsClaims()
        {
            string token = new VoiceTokenIssuer(Secret).Issue("user-1", "party:42", Now, TimeSpan.FromMinutes(5));
            VoiceToken? claims;
            Assert.Equal(VoiceTokenError.None, new VoiceTokenValidator(Secret).Validate(token, Now.AddSeconds(10), out claims));
            Assert.NotNull(claims);
            Assert.Equal("user-1", claims.UserId);
            Assert.Equal("party:42", claims.RoomId);
            Assert.Equal(300, claims.ExpiresAtUnixSeconds - claims.IssuedAtUnixSeconds);
        }

        [Fact]
        public void WrongSecret_IsBadSignature()
        {
            string token = new VoiceTokenIssuer(Secret).Issue("user-1", "room", Now, TimeSpan.FromMinutes(1));
            VoiceToken? claims;
            byte[] other = Encoding.UTF8.GetBytes("ffffffffffffffffffffffffffffffff");
            Assert.Equal(VoiceTokenError.BadSignature, new VoiceTokenValidator(other).Validate(token, Now, out claims));
            Assert.Null(claims);
        }
    }
}

