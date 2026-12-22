// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

#if AA_DELIVERABILITY_CLI
namespace AnointedAutomation.Deliverability.Cli
#else
namespace AnointedAutomation.SEO.Cli
#endif
{
#if AA_DELIVERABILITY_CLI
    internal static partial class DeliverabilityCli
#else
    internal static partial class SeoCli
#endif
    {
        /// <summary>The exit code of a check that failed.</summary>
        internal const int Failed = 1;

        /// <summary>The exit code of a check that passed.</summary>
        internal const int Passed = 0;
    }
}
