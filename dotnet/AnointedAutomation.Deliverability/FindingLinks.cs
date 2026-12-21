// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Globalization;
using System.Resources;

namespace AnointedAutomation.Deliverability
{
    internal static class FindingLinks
    {
        private static readonly ResourceManager Links = new ResourceManager(typeof(FindingLinks));

        internal static string DkimRecord => Rfc(6376, "3.6.1");

        internal static string DkimSha1 => Rfc(8301, "3.1");

        internal static string DmarcDiscovery => Rfc(7489, "6.6.3");

        internal static string DmarcExternal => Rfc(7489, "7.1");

        internal static string DmarcTags => Rfc(7489, "6.3");

        internal static string SenderGuidelines => Required(nameof(SenderGuidelines));

        internal static string UnsubscribeHeader => Rfc(2369, "3.2");

        internal static string UnsubscribePost => Rfc(8058, "3.1");

        internal static string UnsubscribeSignature => Rfc(8058, "4");

        internal static string Rfc(int number, string section) =>
            string.Format(CultureInfo.InvariantCulture, Required("RfcSection"), number, section);

        private static string Required(string name) =>
            Links.GetString(name, CultureInfo.InvariantCulture)
            ?? throw new MissingManifestResourceException(name);
    }
}
