// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Notifications;
using Xunit;

namespace AnointedAutomation.Notifications.Tests
{
    public class InputValidationTests
    {
        private const string EmailChannel = "email";
        private const string MessageId = "msg-1";
        private const string RecipientId = "recipient-1";
        private const string TemplateId = "template";
        /// <summary>
        /// Proves the message constructor throws for a null message id.
        /// </summary>
        [Fact]
        public void Ctor_NullMessageId_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new NotificationMessage(null!, RecipientId, TemplateId, new Dictionary<string, string>(), new Dictionary<string, string>()));
        }

        /// <summary>
        /// Proves the message constructor throws for null metadata.
        /// </summary>
        [Fact]
        public void Ctor_NullMetadata_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new NotificationMessage(MessageId, RecipientId, TemplateId, new Dictionary<string, string>(), null!));
        }

        /// <summary>
        /// Proves the message constructor throws for a null recipient id.
        /// </summary>
        [Fact]
        public void Ctor_NullRecipientId_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new NotificationMessage(MessageId, null!, TemplateId, new Dictionary<string, string>(), new Dictionary<string, string>()));
        }

        /// <summary>
        /// Proves the message constructor throws for a null template id.
        /// </summary>
        [Fact]
        public void Ctor_NullTemplateId_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new NotificationMessage(MessageId, RecipientId, null!, new Dictionary<string, string>(), new Dictionary<string, string>()));
        }

        /// <summary>
        /// Proves the message constructor throws for null values.
        /// </summary>
        [Fact]
        public void Ctor_NullValues_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new NotificationMessage(MessageId, RecipientId, TemplateId, null!, new Dictionary<string, string>()));
        }

        /// <summary>
        /// Proves the formatter constructor throws for a null channel.
        /// </summary>
        [Fact]
        public void FormatterCtor_NullChannel_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new PlaceholderFormatter(null!, "Hi {{name}}"));
        }

        /// <summary>
        /// Proves the formatter constructor throws for a null template.
        /// </summary>
        [Fact]
        public void FormatterCtor_NullTemplate_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new PlaceholderFormatter(EmailChannel, null!));
        }

        /// <summary>
        /// Proves the formatter Format method throws for a null message.
        /// </summary>
        [Fact]
        public void Format_NullMessage_Throws()
        {
            PlaceholderFormatter formatter = new PlaceholderFormatter(EmailChannel, "Hi {{name}}");
            Assert.Throws<ArgumentNullException>(() => formatter.Format(null!));
        }

        /// <summary>
        /// Proves the preferences constructor throws for null excluded channels.
        /// </summary>
        [Fact]
        public void PreferencesCtor_NullExcludedChannels_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new RecipientPreferences(RecipientId, new List<string>(), null!));
        }

        /// <summary>
        /// Proves the preferences constructor throws for null preferred channels.
        /// </summary>
        [Fact]
        public void PreferencesCtor_NullPreferredChannels_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new RecipientPreferences(RecipientId, null!, new HashSet<string>()));
        }

        /// <summary>
        /// Proves the preferences constructor throws for a null recipient id.
        /// </summary>
        [Fact]
        public void PreferencesCtor_NullRecipientId_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new RecipientPreferences(null!, new List<string>(), new HashSet<string>()));
        }

        /// <summary>
        /// Proves the resolution constructor throws for null considered channels.
        /// </summary>
        [Fact]
        public void ResolutionCtor_NullConsidered_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new RouteResolution(null, RouteOutcome.NoEligibleChannel, null!));
        }

        /// <summary>
        /// Proves the route resolver throws for null available channels.
        /// </summary>
        [Fact]
        public void Resolve_NullAvailableChannels_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => RouteResolver.Resolve(new RecipientPreferences(RecipientId, new List<string>(), new HashSet<string>()), null!));
        }

        /// <summary>
        /// Proves the route resolver throws for null preferences.
        /// </summary>
        [Fact]
        public void Resolve_NullPreferences_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => RouteResolver.Resolve(null!, new List<string> { EmailChannel }));
        }

        /// <summary>
        /// Proves the result constructor throws for null missing values.
        /// </summary>
        [Fact]
        public void ResultCtor_NullMissingValues_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new FormatResult(true, "text", null!));
        }

        /// <summary>
        /// Proves the validator throws for a null message.
        /// </summary>
        [Fact]
        public void Validate_NullMessage_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => NotificationValidator.Validate(null!));
        }
    }
}
