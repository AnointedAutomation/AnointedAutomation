// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Notifications;
using Xunit;

namespace AnointedAutomation.Notifications.Tests
{
    /// <summary>Keeps the usage examples in the package README working.</summary>
    public class ReadmeExampleTests
    {
        /// <summary>
        /// Proves the package README quick-start example compiles and runs as written.
        /// </summary>
        [Fact]
        public void ReadmeExample_Compiles_AndRuns()
        {
            NotificationMessage message = new NotificationMessage(
                "msg-1",
                "recipient-1",
                "welcome",
                new Dictionary<string, string> { { "name", "Ada" } },
                new Dictionary<string, string>());

            INotificationFormatter email = new PlaceholderFormatter("email", "Hi {{name}}, welcome!");
            INotificationFormatter sms = new PlaceholderFormatter("sms", "Hi {{name}}!");

            FormatResult emailResult = email.Format(message);
            FormatResult smsResult = sms.Format(message);

            Assert.True(emailResult.Succeeded);
            Assert.Equal("Hi Ada, welcome!", emailResult.Text);
            Assert.True(smsResult.Succeeded);
            Assert.Equal("Hi Ada!", smsResult.Text);

            RecipientPreferences preferences = new RecipientPreferences(
                "recipient-1",
                new List<string> { "sms" },
                new HashSet<string> { "push" });

            RouteResolution route = RouteResolver.Resolve(
                preferences,
                new List<string> { "email", "sms", "push" });

            Assert.Equal("sms", route.Channel);
            Assert.Equal(RouteOutcome.Preferred, route.Outcome);
        }
    }
}
