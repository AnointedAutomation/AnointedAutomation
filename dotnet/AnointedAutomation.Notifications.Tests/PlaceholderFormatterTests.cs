// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Notifications;
using Xunit;

namespace AnointedAutomation.Notifications.Tests
{
    public class PlaceholderFormatterTests
    {
        private const string EmailChannel = "email";
        private const string MessageId = "msg-1";
        private const string RecipientId = "recipient-1";
        private const string WelcomeTemplate = "welcome";
        /// <summary>
        /// Proves a template with an unclosed {{ makes the constructor throw.
        /// </summary>
        [Fact]
        public void Ctor_UnclosedPlaceholder_Throws()
        {
            Assert.Throws<ArgumentException>(() => new PlaceholderFormatter(EmailChannel, "Hi {{name"));
        }

        /// <summary>
        /// Proves email and sms formatters produce their own texts from the same message.
        /// </summary>
        [Fact]
        public void Format_EmailAndSmsChannels_ProduceTheirTexts()
        {
            NotificationMessage message = new NotificationMessage(MessageId, RecipientId, WelcomeTemplate,
                new Dictionary<string, string> { { "name", "Ada" } }, new Dictionary<string, string>());

            INotificationFormatter email = new PlaceholderFormatter(EmailChannel, "Hi {{name}}, welcome!");
            INotificationFormatter sms = new PlaceholderFormatter("sms", "Hi {{name}}!");

            FormatResult emailResult = email.Format(message);
            FormatResult smsResult = sms.Format(message);

            Assert.True(emailResult.Succeeded);
            Assert.Equal("Hi Ada, welcome!", emailResult.Text);
            Assert.True(smsResult.Succeeded);
            Assert.Equal("Hi Ada!", smsResult.Text);
            Assert.Equal(EmailChannel, email.Channel);
            Assert.Equal("sms", sms.Channel);
        }

        /// <summary>
        /// Proves a missing placeholder value fails with the missing name listed and null text.
        /// </summary>
        [Fact]
        public void Format_MissingValue_FailsWithNameAndNullText()
        {
            NotificationMessage message = new NotificationMessage(MessageId, RecipientId, WelcomeTemplate,
                new Dictionary<string, string>(), new Dictionary<string, string>());

            PlaceholderFormatter formatter = new PlaceholderFormatter(EmailChannel, "Hi {{name}}, welcome!");
            FormatResult result = formatter.Format(message);

            Assert.False(result.Succeeded);
            Assert.Null(result.Text);
            Assert.Single(result.MissingValues);
            Assert.Equal("name", result.MissingValues[0]);
        }

        /// <summary>
        /// Proves a value containing a placeholder is inserted exactly and not rescanned.
        /// </summary>
        [Fact]
        public void Format_ValueContainingPlaceholder_IsNotRescanned()
        {
            NotificationMessage message = new NotificationMessage(MessageId, RecipientId, WelcomeTemplate,
                new Dictionary<string, string> { { "name", "{{code}}" } }, new Dictionary<string, string>());

            PlaceholderFormatter formatter = new PlaceholderFormatter(EmailChannel, "Hi {{name}}!");
            FormatResult result = formatter.Format(message);

            Assert.True(result.Succeeded);
            Assert.Equal("Hi {{code}}!", result.Text);
        }
    }
}
