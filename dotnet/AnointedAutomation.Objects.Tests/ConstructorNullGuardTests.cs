// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Objects.Account;
using AnointedAutomation.Objects.Billing;
using AnointedAutomation.Objects.Google;
using Xunit;

namespace AnointedAutomation.Objects.Tests
{
    public class ConstructorNullGuardTests
    {
        private static Bill FullBill(Address address, List<string> orders, PaymentCredentials paymentTypes,
            List<Purchase> purchases, List<Purchase> refunds, List<Subscription> subscriptions)
        {
            return new Bill("u1", address, orders, paymentTypes, purchases, refunds, subscriptions);
        }

        private static Bill ValidBill()
        {
            return FullBill(new Address(), new List<string>(), new PaymentCredentials(), new List<Purchase>(),
                new List<Purchase>(), new List<Subscription>());
        }

        private static User LegacyUser(List<IPInfo> ipAddresses, Profile profile)
        {
            return new User(default, default, "a@x.com", false, ipAddresses, default, null, profile, "user",
                TimeSpan.Zero, "u1", "name", null, default);
        }

        /// <summary>
        /// A Bill built without a billing address fails at construction instead of storing a blank Address:
        /// ArgumentNullException names addressBilling.
        /// </summary>
        [Fact]
        public void Bill_NullAddress_ThrowsArgumentNull()
        {
            ArgumentNullException ex = Assert.Throws<ArgumentNullException>(() =>
                FullBill(null!, new List<string>(), new PaymentCredentials(), new List<Purchase>(),
                    new List<Purchase>(), new List<Subscription>()));

            Assert.Equal("addressBilling", ex.ParamName);
        }

        /// <summary>
        /// A Bill built without an order list fails at construction instead of storing an empty list:
        /// ArgumentNullException names orders.
        /// </summary>
        [Fact]
        public void Bill_NullOrders_Throws()
        {
            ArgumentNullException ex = Assert.Throws<ArgumentNullException>(() =>
                FullBill(new Address(), null!, new PaymentCredentials(), new List<Purchase>(),
                    new List<Purchase>(), new List<Subscription>()));

            Assert.Equal("orders", ex.ParamName);
        }

        /// <summary>
        /// A Bill built without payment information fails at construction instead of storing blank credentials:
        /// ArgumentNullException names paymentTypes.
        /// </summary>
        [Fact]
        public void Bill_NullPaymentTypes_Throws()
        {
            ArgumentNullException ex = Assert.Throws<ArgumentNullException>(() =>
                FullBill(new Address(), new List<string>(), null!, new List<Purchase>(),
                    new List<Purchase>(), new List<Subscription>()));

            Assert.Equal("paymentTypes", ex.ParamName);
        }

        /// <summary>
        /// A Bill built without a purchase list fails at construction instead of storing an empty list:
        /// ArgumentNullException names purchases.
        /// </summary>
        [Fact]
        public void Bill_NullPurchases_Throws()
        {
            ArgumentNullException ex = Assert.Throws<ArgumentNullException>(() =>
                FullBill(new Address(), new List<string>(), new PaymentCredentials(), null!,
                    new List<Purchase>(), new List<Subscription>()));

            Assert.Equal("purchases", ex.ParamName);
        }

        /// <summary>
        /// A Bill built without a refund list fails at construction instead of storing an empty list:
        /// ArgumentNullException names refunds.
        /// </summary>
        [Fact]
        public void Bill_NullRefunds_Throws()
        {
            ArgumentNullException ex = Assert.Throws<ArgumentNullException>(() =>
                FullBill(new Address(), new List<string>(), new PaymentCredentials(), new List<Purchase>(),
                    null!, new List<Subscription>()));

            Assert.Equal("refunds", ex.ParamName);
        }

        /// <summary>
        /// A Bill built without a subscription list fails at construction instead of storing an empty list:
        /// ArgumentNullException names subscriptions.
        /// </summary>
        [Fact]
        public void Bill_NullSubscriptions_Throws()
        {
            ArgumentNullException ex = Assert.Throws<ArgumentNullException>(() =>
                FullBill(new Address(), new List<string>(), new PaymentCredentials(), new List<Purchase>(),
                    new List<Purchase>(), null!));

            Assert.Equal("subscriptions", ex.ParamName);
        }

        /// <summary>
        /// A Bill given every argument stores the very instances it was handed, so the guards changed no assignment.
        /// </summary>
        [Fact]
        public void Bill_AllArgumentsGiven_AssignsSameInstances()
        {
            Address address = new Address();
            List<string> orders = new List<string> { "o1" };
            PaymentCredentials paymentTypes = new PaymentCredentials();
            List<Purchase> purchases = new List<Purchase>();
            List<Purchase> refunds = new List<Purchase>();
            List<Subscription> subscriptions = new List<Subscription>();

            Bill bill = FullBill(address, orders, paymentTypes, purchases, refunds, subscriptions);

            Assert.Same(address, bill.AdressBilling);
            Assert.Same(orders, bill.Orders);
            Assert.Same(paymentTypes, bill.PaymentTypesOnFile);
            Assert.Same(purchases, bill.Purchases);
            Assert.Same(refunds, bill.Refunds);
            Assert.Same(subscriptions, bill.Subscriptions);
        }

        /// <summary>
        /// A Contact built without a first name fails at construction instead of storing an empty string:
        /// ArgumentNullException names firstName.
        /// </summary>
        [Fact]
        public void Contact_NullFirstName_ThrowsArgumentNull()
        {
            ArgumentNullException ex = Assert.Throws<ArgumentNullException>(() =>
                new Contact(new DateTime(1990, 1, 1), null!, "Doe", "Q", 0));

            Assert.Equal("firstName", ex.ParamName);
        }

        /// <summary>
        /// A Contact built with an empty first name fails at construction, the same silent blank the null case is:
        /// ArgumentException names firstName.
        /// </summary>
        [Fact]
        public void Contact_EmptyFirstName_ThrowsArgument()
        {
            ArgumentException ex = Assert.Throws<ArgumentException>(() =>
                new Contact(new DateTime(1990, 1, 1), "", "Doe", "Q", 0));

            Assert.Equal("firstName", ex.ParamName);
        }

        /// <summary>
        /// A Contact built with an empty last name fails at construction instead of storing an empty string:
        /// ArgumentException names lastName.
        /// </summary>
        [Fact]
        public void Contact_EmptyLastName_ThrowsArgument()
        {
            ArgumentException ex = Assert.Throws<ArgumentException>(() =>
                new Contact(new DateTime(1990, 1, 1), "Jane", "", "Q", 0));

            Assert.Equal("lastName", ex.ParamName);
        }

        /// <summary>
        /// The legacy User constructor rejects a null IP address list instead of substituting an empty one:
        /// ArgumentNullException names ipAddresses.
        /// </summary>
        [Fact]
        public void User_NullIpAddresses_Throws()
        {
            ArgumentNullException ex = Assert.Throws<ArgumentNullException>(() =>
                LegacyUser(null!, new Profile()));

            Assert.Equal("ipAddresses", ex.ParamName);
        }

        /// <summary>
        /// The legacy User constructor rejects a null profile instead of substituting a blank one:
        /// ArgumentNullException names profile.
        /// </summary>
        [Fact]
        public void User_NullProfile_Throws()
        {
            ArgumentNullException ex = Assert.Throws<ArgumentNullException>(() =>
                LegacyUser(new List<IPInfo>(), null!));

            Assert.Equal("profile", ex.ParamName);
        }

        /// <summary>
        /// GoogleObjects rejects a null token info instead of substituting a blank one: ArgumentNullException names
        /// googleTokenInfo.
        /// </summary>
        [Fact]
        public void GoogleObjects_NullTokenInfo_Throws()
        {
            ArgumentNullException ex = Assert.Throws<ArgumentNullException>(() =>
                new GoogleObjects(null!, new UserProfile()));

            Assert.Equal("googleTokenInfo", ex.ParamName);
        }

        /// <summary>
        /// GoogleObjects rejects a null user profile instead of substituting a blank one: ArgumentNullException
        /// names userProfile.
        /// </summary>
        [Fact]
        public void GoogleObjects_NullUserProfile_Throws()
        {
            ArgumentNullException ex = Assert.Throws<ArgumentNullException>(() =>
                new GoogleObjects(new GoogleTokenInfo(), null!));

            Assert.Equal("userProfile", ex.ParamName);
        }

        /// <summary>
        /// PaginatedResponse rejects a null data list instead of substituting an empty one: ArgumentNullException
        /// names data.
        /// </summary>
        [Fact]
        public void PaginatedResponse_NullData_Throws()
        {
            ArgumentNullException ex = Assert.Throws<ArgumentNullException>(() =>
                new PaginatedResponse<string>(null!, 1, 10, 5));

            Assert.Equal("data", ex.ParamName);
        }

        /// <summary>
        /// The parameterless constructors serializers use still produce an empty bill, so deserialization keeps
        /// working now that the parameterized overloads throw.
        /// </summary>
        [Fact]
        public void ParameterlessConstructors_StillExist_ForSerializers()
        {
            Assert.Null(new Bill().AdressBilling);
            Assert.Null(new Contact().FirstName);
            Assert.Null(new User().IPAddresses);
            Assert.Null(new GoogleObjects().GoogleTokenInfo);
            Assert.Empty(new PaginatedResponse<string>().Data);
        }
    }
}
