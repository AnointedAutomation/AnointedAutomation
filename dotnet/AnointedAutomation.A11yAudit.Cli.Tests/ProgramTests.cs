// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.A11yAudit.Cli;
using Xunit;

namespace AnointedAutomation.A11yAudit.Cli.Tests
{
    /// <summary>
    /// Covers #849: the command-line stub. It must never look like a passing audit, so any call reports the missing
    /// implementation and returns the invalid-arguments exit code until #856 adds the real behaviour.
    /// </summary>
    public class ProgramTests
    {
        /// <summary>Proves any arguments return exit code 2, which CI reads as a refused run rather than a pass.</summary>
        [Fact]
        public void Main_AnyArgs_Returns2()
        {
            int exitCode = Program.Main(new string[] { "--help" });

            Assert.Equal(2, exitCode);
        }
    }
}
