// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Xunit;

namespace AnointedAutomation.Utility.Tests
{
    public sealed class UtilityTests
    {
        [Fact]
        public void ExitCodesDistinguishBadArgumentsFromFailedChecks()
        {
            Assert.Equal(0, CommandLine.ExitCodes.Passed);
            Assert.Equal(1, CommandLine.ExitCodes.Failed);
            Assert.Equal(2, CommandLine.ExitCodes.UsageError);
        }

        [Fact]
        public void RegexExecutionReturnsTheOperationResult()
        {
            Assert.Equal(42, RegexExecution.Run(() => 42));
        }
    }
}
