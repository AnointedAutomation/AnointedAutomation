// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.APIMiddleware;
using AnointedAutomation.APIMiddleware.BotDefense;
using AnointedAutomation.APIMiddleware.BotDefense.WebBotAuth;
using AnointedAutomation.Logging;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.APIMiddlewares.Tests
{
    internal static class BotAuthFixtures
    {
        internal const string Agent = "https://agent.example";

        internal const string KeyId = "key-1";

        internal const string Target = "https://shop.example/pricing?plan=pro";
    }
}
