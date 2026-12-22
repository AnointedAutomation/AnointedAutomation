// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

#if AA_ADGRANTSCOMPLIANCE_CLI
namespace AnointedAutomation.AdGrantsCompliance.Cli
#elif AA_DELIVERABILITY_CLI
namespace AnointedAutomation.Deliverability.Cli
#else
namespace AnointedAutomation.SEO.Cli
#endif
{
#if AA_ADGRANTSCOMPLIANCE_CLI
    internal static partial class AdGrantsCli
#elif AA_DELIVERABILITY_CLI
    internal static partial class DeliverabilityCli
#else
    internal static partial class SeoCli
#endif
    {
        /// <summary>The exit code of invalid arguments or a file that cannot be read.</summary>
        internal const int UsageError = 2;
    }
}
