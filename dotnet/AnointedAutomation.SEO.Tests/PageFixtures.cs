// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.SEO.Audit;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.SEO.Tests
{
    internal static class PageFixtures
    {
        internal const string Origin = "https://example.com";

        internal static string Sitemap(params string[] urls)
        {
            StringBuilder xml = new StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\"?><urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">");
            for (int i = 0; i < urls.Length; i++)
            {
                xml.Append("<url><loc>").Append(urls[i]).Append("</loc></url>");
            }
            xml.Append("</urlset>");
            return xml.ToString();
        }
    }
}
