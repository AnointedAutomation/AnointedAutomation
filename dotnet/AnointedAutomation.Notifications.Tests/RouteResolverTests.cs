// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using AnointedAutomation.Notifications;
using Xunit;

namespace AnointedAutomation.Notifications.Tests
{
    public class RouteResolverTests
    {
        private const string EmailChannel = "email";
        private const string RecipientId = "recipient-1";
        /// <summary>
        /// Proves duplicate routes are considered once.
        /// </summary>
        [Fact]
        public void Resolve_DuplicateRoutes_ConsideredOnce()
        {
            RecipientPreferences preferences = new RecipientPreferences(RecipientId, new List<string> { "sms", "sms" }, new HashSet<string>());
            RouteResolution route = RouteResolver.Resolve(preferences, new List<string> { "sms", EmailChannel });
            Assert.Equal("sms", route.Channel);
            Assert.Equal(1, route.Considered.Count(c => string.Equals(c, "sms", StringComparison.Ordinal)));
        }

        /// <summary>
        /// Proves no eligible channel returns a null channel and NoEligibleChannel.
        /// </summary>
        [Fact]
        public void Resolve_NoEligibleChannel_ReturnsNullChannel()
        {
            RecipientPreferences preferences = new RecipientPreferences(RecipientId, new List<string> { "sms" }, new HashSet<string> { "sms" });
            RouteResolution route = RouteResolver.Resolve(preferences, new List<string> { "sms" });
            Assert.Null(route.Channel);
            Assert.Equal(RouteOutcome.NoEligibleChannel, route.Outcome);
            Assert.Empty(route.Considered);
        }

        /// <summary>
        /// Proves an available preferred channel is chosen with outcome Preferred.
        /// </summary>
        [Fact]
        public void Resolve_PreferredAvailable_ReturnsPreferred()
        {
            RecipientPreferences preferences = new RecipientPreferences(RecipientId, new List<string> { "sms" }, new HashSet<string>());
            RouteResolution route = RouteResolver.Resolve(preferences, new List<string> { EmailChannel, "sms" });
            Assert.Equal("sms", route.Channel);
            Assert.Equal(RouteOutcome.Preferred, route.Outcome);
        }

        /// <summary>
        /// Proves an excluded preferred channel falls back to an available fallback channel.
        /// </summary>
        [Fact]
        public void Resolve_PreferredExcluded_ReturnsFallback()
        {
            RecipientPreferences preferences = new RecipientPreferences(RecipientId, new List<string> { "sms" }, new HashSet<string> { "sms" });
            RouteResolution route = RouteResolver.Resolve(preferences, new List<string> { EmailChannel, "sms" });
            Assert.Equal(EmailChannel, route.Channel);
            Assert.Equal(RouteOutcome.Fallback, route.Outcome);
        }

        /// <summary>
        /// Proves the same inputs always produce the same result.
        /// </summary>
        [Fact]
        public void Resolve_SameInputs_SameResult()
        {
            RecipientPreferences preferences = new RecipientPreferences(RecipientId, new List<string> { "sms" }, new HashSet<string>());
            RouteResolution first = RouteResolver.Resolve(preferences, new List<string> { EmailChannel, "sms" });
            RouteResolution second = RouteResolver.Resolve(preferences, new List<string> { EmailChannel, "sms" });
            Assert.Equal(first.Channel, second.Channel);
            Assert.Equal(first.Outcome, second.Outcome);
            Assert.Equal(first.Considered.Count, second.Considered.Count);
        }

        /// <summary>
        /// Proves Unknown is value 0 and the resolver never returns it.
        /// </summary>
        [Fact]
        public void RouteOutcome_DefaultIsUnknown_AndResolverNeverReturnsIt()
        {
            Assert.Equal(0, (int)RouteOutcome.Unknown);
            Assert.Equal(RouteOutcome.Unknown, default(RouteOutcome));
            RecipientPreferences preferred = new RecipientPreferences(RecipientId, new List<string> { "sms" }, new HashSet<string>());
            RecipientPreferences none = new RecipientPreferences(RecipientId, new List<string>(), new HashSet<string>());
            Assert.NotEqual(RouteOutcome.Unknown, RouteResolver.Resolve(preferred, new List<string>()).Outcome);
            Assert.NotEqual(RouteOutcome.Unknown, RouteResolver.Resolve(preferred, new List<string> { EmailChannel, "sms" }).Outcome);
            Assert.NotEqual(RouteOutcome.Unknown, RouteResolver.Resolve(preferred, new List<string> { EmailChannel }).Outcome);
            Assert.NotEqual(RouteOutcome.Unknown, RouteResolver.Resolve(none, new List<string> { EmailChannel }).Outcome);
            Assert.NotEqual(RouteOutcome.Unknown, RouteResolver.Resolve(none, new List<string>()).Outcome);
        }
    }
}
