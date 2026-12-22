// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Utility.CommandLine
{
    /// <summary>Exit codes returned by the command-line tools.</summary>
    public static class ExitCodes
    {
        /// <summary>A check reported findings at or above the failure threshold.</summary>
        public const int Failed = 1;
        /// <summary>The command completed successfully.</summary>
        public const int Passed = 0;
        /// <summary>The arguments or input file were invalid.</summary>
        public const int UsageError = 2;
    }
}
