// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Xunit;

namespace AnointedAutomation.Shopify.Tests
{
    /// <summary>Exact default wire output captured at fa082d65 before member ordering.</summary>
    public class WireOrderTests
    {
        [Fact]
        public void Serialize_Order_PreservesWireOrder()
        {
            const string systemJson = """{"AppId":null,"BillingAddress":null,"BrowserIp":null,"BuyerAcceptsMarketing":null,"CancelReason":null,"CancelledAt":null,"CartToken":null,"CheckoutToken":null,"CheckoutId":null,"ClientDetails":null,"ClosedAt":null,"Confirmed":null,"CreatedAt":null,"Currency":null,"Customer":null,"CustomerLocale":null,"DeviceId":null,"DiscountCodes":null,"DiscountApplications":null,"Email":null,"FinancialStatus":null,"Fulfillments":null,"FulfillmentStatus":null,"Phone":null,"Tags":null,"LandingSite":null,"LineItems":null,"LocationId":null,"Name":null,"Note":null,"NoteAttributes":null,"Number":null,"OrderNumber":null,"OrderStatusUrl":null,"PaymentGatewayNames":null,"ProcessedAt":null,"ReferringSite":null,"Refunds":null,"ShippingAddress":null,"ShippingLines":null,"SourceIdentifier":null,"SourceName":null,"SubtotalPrice":null,"TaxLines":null,"TaxesIncluded":null,"Test":null,"Token":null,"TotalDiscounts":null,"TotalLineItemsPrice":null,"TotalTipReceived":null,"TotalPrice":null,"TotalTax":null,"TotalWeight":null,"UpdatedAt":null,"UserId":null,"Transactions":null,"Metafields":null,"CurrentTotalDutiesSet":null,"OriginalTotalDutiesSet":null,"PresentmentCurrency":null,"TotalLineItemsPriceSet":null,"TotalDiscountsSet":null,"TotalShippingPriceSet":null,"SubtotalPriceSet":null,"TotalPriceSet":null,"TotalOutstanding":null,"TotalTaxSet":null,"EstimatedTaxes":null,"CurrentSubtotalPrice":null,"CurrentSubtotalPriceSet":null,"CurrentTotalDiscounts":null,"CurrentTotalDiscountsSet":null,"CurrentTotalPrice":null,"CurrentTotalPriceSet":null,"CurrentTotalTax":null,"CurrentTotalTaxSet":null,"PaymentTerms":null,"CurrentTotalAdditionalFeesSet":null,"OriginalTotalAdditionalFeesSet":null,"PoNumber":null,"TaxExempt":null,"Company":null,"Id":null,"AdminGraphQLAPIId":null}""";
            const string newtonsoftJson = """{"app_id":null,"billing_address":null,"browser_ip":null,"buyer_accepts_marketing":null,"cancel_reason":null,"cancelled_at":null,"cart_token":null,"checkout_token":null,"checkout_id":null,"client_details":null,"closed_at":null,"confirmed":null,"created_at":null,"currency":null,"customer":null,"customer_locale":null,"device_id":null,"discount_codes":null,"discount_applications":null,"email":null,"financial_status":null,"fulfillments":null,"fulfillment_status":null,"phone":null,"tags":null,"landing_site":null,"line_items":null,"location_id":null,"name":null,"note":null,"note_attributes":null,"number":null,"order_number":null,"order_status_url":null,"payment_gateway_names":null,"processed_at":null,"referring_site":null,"refunds":null,"shipping_address":null,"shipping_lines":null,"source_identifier":null,"source_name":null,"subtotal_price":null,"tax_lines":null,"taxes_included":null,"test":null,"token":null,"total_discounts":null,"total_line_items_price":null,"total_tip_received":null,"total_price":null,"total_tax":null,"total_weight":null,"updated_at":null,"user_id":null,"transactions":null,"metafields":null,"current_total_duties_set":null,"original_total_duties_set":null,"presentment_currency":null,"total_line_items_price_set":null,"total_discounts_set":null,"total_shipping_price_set":null,"subtotal_price_set":null,"total_price_set":null,"total_outstanding":null,"total_tax_set":null,"estimated_taxes":null,"current_subtotal_price":null,"current_subtotal_price_set":null,"current_total_discounts":null,"current_total_discounts_set":null,"current_total_price":null,"current_total_price_set":null,"current_total_tax":null,"current_total_tax_set":null,"payment_terms":null,"current_total_additional_fees_set":null,"original_total_additional_fees_set":null,"po_number":null,"tax_exempt":null,"company":null,"id":null,"admin_graphql_api_id":null}""";
            global::AnointedAutomation.Shopify.Order model = new global::AnointedAutomation.Shopify.Order();

            Assert.Equal(systemJson, System.Text.Json.JsonSerializer.Serialize(model));
            Assert.Equal(newtonsoftJson, Newtonsoft.Json.JsonConvert.SerializeObject(model));
        }

        [Fact]
        public void Serialize_Product_PreservesWireOrder()
        {
            const string systemJson = """{"Title":null,"BodyHtml":null,"CreatedAt":null,"UpdatedAt":null,"PublishedAt":null,"Vendor":null,"ProductType":null,"Handle":null,"TemplateSuffix":null,"PublishedScope":null,"Tags":null,"Status":null,"Variants":null,"Options":null,"Images":null,"Metafields":null,"VariantGids":null,"Id":null,"AdminGraphQLAPIId":null}""";
            const string newtonsoftJson = """{"title":null,"body_html":null,"published_at":null,"vendor":null,"product_type":null,"handle":null,"template_suffix":null,"published_scope":null,"tags":null,"status":null,"variants":null,"options":null,"images":null,"metafields":null,"variant_gids":null,"id":null,"admin_graphql_api_id":null}""";
            global::AnointedAutomation.Shopify.Product model = new global::AnointedAutomation.Shopify.Product();

            Assert.Equal(systemJson, System.Text.Json.JsonSerializer.Serialize(model));
            Assert.Equal(newtonsoftJson, Newtonsoft.Json.JsonConvert.SerializeObject(model));
        }

        [Fact]
        public void Serialize_ShopifyUserError_PreservesWireOrder()
        {
            const string expected = """{"Field":null,"Message":null,"Code":null}""";
            global::AnointedAutomation.Shopify.GraphQL.Models.ShopifyUserError model = new global::AnointedAutomation.Shopify.GraphQL.Models.ShopifyUserError();

            Assert.Equal(expected, System.Text.Json.JsonSerializer.Serialize(model));
            Assert.Equal(expected, Newtonsoft.Json.JsonConvert.SerializeObject(model));
        }
    }
}
