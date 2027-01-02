// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.ETL.Recipes;
using Xunit;

namespace AnointedAutomation.ETL.Recipes.Tests
{
    /// <summary>
    /// Proves the ETL.Recipes public model constructors validate their inputs, so a blank required field fails fast.
    /// </summary>
    public sealed class ShopifyStoreModelTests
    {
        /// <summary>
        /// Proves a Shopify redirect requires both paths to start with a slash.
        /// </summary>
        [Fact]
        public void ShopifyRedirect_RequiresLeadingSlash()
        {
            Assert.Throws<ArgumentException>(() => new ShopifyRedirect("products/1", "/products/1"));
        }
    }
}