// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.Json;

namespace AnointedAutomation.SEO.Feeds
{
    internal static class FeedPrices
    {
        internal static string? PriceText(decimal? amount, string? currency)
        {
            if (!amount.HasValue)
            {
                return null;
            }
            string value = amount.Value.ToString("0.00", CultureInfo.InvariantCulture);
            return string.IsNullOrWhiteSpace(currency) ? value : value + " " + currency;
        }
    }
}
