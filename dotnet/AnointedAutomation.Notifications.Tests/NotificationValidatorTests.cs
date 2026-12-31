// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Notifications;
using Xunit;

namespace AnointedAutomation.Notifications.Tests
{
    /// <summary>Tests for the notification validator.</summary>
    public class NotificationValidatorTests
    {
        /// <summary>
        /// Proves a blank recipient id and a blank message id each return one required finding.
        /// </summary>
        [Fact]
        public void Validate_BlankRecipientAndMessageId_ReturnsTwoFindings()
        {
            NotificationMessage message = new NotificationMessage(string.Empty, string.Empty, "template", new Dictionary<string, string>(), new Dictionary<string, string>());
            IReadOnlyList<NotificationFinding> findings = NotificationValidator.Validate(message);
            Assert.Equal(2, findings.Count);
            Assert.Equal("MessageId", findings[0].Field);
            Assert.Equal("required", findings[0].Code);
            Assert.Equal("RecipientId", findings[1].Field);
            Assert.Equal("required", findings[1].Code);
        }

        /// <summary>
        /// Proves a complete message returns no findings.
        /// </summary>
        [Fact]
        public void Validate_CompleteMessage_ReturnsNone()
        {
            NotificationMessage message = new NotificationMessage("msg-1", "recipient-1", "template", new Dictionary<string, string>(), new Dictionary<string, string>());
            IReadOnlyList<NotificationFinding> findings = NotificationValidator.Validate(message);
            Assert.Empty(findings);
        }
    }
}
