// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Objects.Billing;
using Xunit;

namespace AnointedAutomation.Objects.Tests
{
    public class SubscriptionTests
    {
        [Fact]
        public void ConstructorKeepsInheritedTaxAmountInTotal()
        {
            Product item = new Product("Plan", 2m, "USD", 10m, "plan", 3);
            Subscription subscription = Create(item, 10m, 4m, 1m);

            Assert.Equal(10m, subscription.taxPercentage);
            Assert.Equal(0m, subscription.taxAmount);
            Assert.Equal(37m, subscription.total);
        }

        [Fact]
        public void ConstructorRejectsTaxOverflowEvenWhenTotalFits()
        {
            Product item = new Product("Plan", 0m, "USD", decimal.MaxValue, "plan", 1);
            Assert.Throws<OverflowException>(() => Create(item, 200m, 0m, 0m));
        }

        private static Subscription Create(Product item, decimal rate, decimal donation, decimal tip)
        {
            Address address = new Address();
            return new Subscription(address, address, true, false, "Company", donation, false, true, true,
                item, default, new Contact(), DateTime.UnixEpoch, "US", rate, DateTime.UnixEpoch, tip, "Monthly");
        }
    }
}
