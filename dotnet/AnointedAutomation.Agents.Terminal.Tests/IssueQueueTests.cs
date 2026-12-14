// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace AnointedAutomation.Agents.Terminal.Tests
{
    /// <summary>
    /// Unit tests for ordering the issue queue.
    /// </summary>
    public class IssueQueueTests
    {
        private static readonly DateTimeOffset Base = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        private static QueueIssue Issue(int number, int daysOld, params string[] labels)
        {
            return new QueueIssue(number, "issue " + number, labels, Base.AddDays(-daysOld));
        }

        /// <summary>
        /// Proves security comes before bugs, bugs before the rest, documentation last, then severity, then oldest.
        /// </summary>
        [Fact]
        public void Order_SecurityBugRestDocumentation_ThenSeverityThenOldest()
        {
            List<QueueIssue> issues = new List<QueueIssue>
            {
                Issue(1, 5, "documentation", "bug", "severity:critical"),
                Issue(2, 1, "enhancement"),
                Issue(3, 3, "bug", "severity:low"),
                Issue(4, 2, "security"),
                Issue(5, 9, "bug", "sev-2", "severity:low"),
                Issue(6, 4, "bug", "severity:low"),
                Issue(7, 8, "enhancement", "severity:high")
            };

            IReadOnlyList<QueueIssue> ordered = IssueQueue.Order(issues, new string[0]);

            Assert.Equal(new[] { 4, 5, 6, 3, 7, 2, 1 }, ordered.Select(issue => issue.Number).ToArray());
        }

        /// <summary>
        /// Proves a skip label drops the issue whatever its letter case.
        /// </summary>
        [Fact]
        public void Order_SkipLabelCaseInsensitive_Dropped()
        {
            List<QueueIssue> issues = new List<QueueIssue>
            {
                Issue(1, 1, "bug", "On-Hold"),
                Issue(2, 1, "bug"),
                Issue(3, 1, "enhancement", "NEEDS-MANAGER")
            };

            IReadOnlyList<QueueIssue> ordered = IssueQueue.Order(issues, new[] { "on-hold", "needs-manager" });

            Assert.Equal(new[] { 2 }, ordered.Select(issue => issue.Number).ToArray());
        }

        /// <summary>
        /// Proves equal issues keep a stable order by number.
        /// </summary>
        [Fact]
        public void Order_SameEverything_OrderedByNumber()
        {
            List<QueueIssue> issues = new List<QueueIssue> { Issue(9, 1), Issue(3, 1) };

            Assert.Equal(new[] { 3, 9 }, IssueQueue.Order(issues, new string[0]).Select(issue => issue.Number).ToArray());
        }
    }
}
