// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using AnointedAutomation.Objects.Billing;
using Xunit;

namespace AnointedAutomation.Objects.Tests
{
    public class BillTests
    {
        [Fact]
        public void GetPrimaryPayment_NullPaymentTypesOnFile_ReturnsNull()
        {
            Bill bill = new Bill();
            bill.PaymentTypesOnFile = null;
            Assert.Null(bill.GetPrimaryPayment());
        }
    }
}
