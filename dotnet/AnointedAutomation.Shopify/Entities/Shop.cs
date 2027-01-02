// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;
using System;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify shop.</summary>
public class Shop : ShopifyObject
{
    /// <summary>
    /// The shop's street address.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("address1", Order = -1000)]
    public string? Address1 { get; set; }

    /// <summary>
    /// The optional second line of the shop's street address.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("address2", Order = -999)]
    public string? Address2 { get; set; }

    /// <summary>
    /// Whether the shop is capable of accepting payments directly through the Checkout API.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-983)]
    [JsonProperty("checkout_api_supported", Order = -983)]
    public bool? CheckoutApiSupported { get; set; }

    /// <summary>
    /// The city in which the shop is located.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("city", Order = -998)]
    public string? City { get; set; }

    /// <summary>
    /// The shop's country (by default equal to the two-letter country code).
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("country", Order = -997)]
    public string? Country { get; set; }

    /// <summary>
    /// The two-letter country code corresponding to the shop's country.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("country_code", Order = -996)]
    public string? CountryCode { get; set; }

    /// <summary>
    /// The shop's normalized country name.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
    [JsonProperty("country_name", Order = -995)]
    public string? CountryName { get; set; }

    /// <summary>
    /// The setting for whether the shop is applying taxes on a per-county basis or not (US-only). Valid values are: "true" or "null."
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-957)]
    [JsonProperty("county_taxes", Order = -957)]
    public bool? CountyTaxes { get; set; }

    /// <summary>
    /// The date and time when the shop was created.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
    [JsonProperty("created_at", Order = -994)]
    public DateTimeOffset? CreatedAt { get; set; }

    /// <summary>
    /// The three-letter code for the currency that the shop accepts.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-992)]
    [JsonProperty("currency", Order = -992)]
    public string? Currency { get; set; }

    /// <summary>
    /// The customer's email.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
    [JsonProperty("customer_email", Order = -993)]
    public string? CustomerEmail { get; set; }

    /// <summary>
    /// The shop's description.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-991)]
    [JsonProperty("description", Order = -991)]
    public string? Description { get; set; }

    /// <summary>
    /// The shop's domain.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-990)]
    [JsonProperty("domain", Order = -990)]
    public string? Domain { get; set; }


    /// <summary>
    /// Whether the shop is eligible to receive a free credit card reader from Shopify.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-985)]
    [JsonProperty("eligible_for_card_reader_giveaway", Order = -985)]
    public bool? EligibleForCardReaderGiveaway { get; set; }


    /// <summary>
    /// Whether the shop is eligible to use Shopify Payments.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-984)]
    [JsonProperty("eligible_for_payments", Order = -984)]
    public bool? EligibleForPayments { get; set; }
    /// <summary>
    /// The contact email address for the shop.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-989)]
    [JsonProperty("email", Order = -989)]
    public string? Email { get; set; }
    /// <summary>
    /// Enabled currencies
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-988)]
    [JsonProperty("enabled_presentment_currencies", Order = -988)]
    public string[]? EnabledPresentmentCurrencies { get; set; }

    /// <summary>
    /// Present when a shop has a google app domain. It will be returned as a URL, else null.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-987)]
    [JsonProperty("google_apps_domain", Order = -987)]
    public string? GoogleAppsDomain { get; set; }

    /// <summary>
    /// Present if a shop has google apps enabled. Those shops with this feature will be able to login to the google apps login.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-986)]
    [JsonProperty("google_apps_login_enabled", Order = -986)]
    public string? GoogleAppsLoginEnabled { get; set; }
    /// <summary>
    /// Whether any active discounts exist for the shop.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-982)]
    [JsonProperty("has_discounts", Order = -982)]
    public bool? HasDiscounts { get; set; }

    /// <summary>
    /// Whether any active gift cards exist for the shop.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-981)]
    [JsonProperty("has_gift_cards", Order = -981)]
    public bool? HasGiftCards { get; set; }

    /// <summary>
    /// Indicates whether the shop has web-based storefront or not.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-953)]
    [JsonProperty("has_storefront", Order = -953)]
    public bool? HasStorefront { get; set; }

    /// <summary>
    /// The named timezone assigned by the IANA.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-955)]
    [JsonProperty("iana_timezone", Order = -955)]
    public string? IANATimezone { get; set; }

    /// <summary>
    /// Geographic coordinate specifying the north/south location of a shop.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-980)]
    [JsonProperty("latitude", Order = -980)]
    public string? Latitude { get; set; }
    /// <summary>
    /// Geographic coordinate specifying the east/west location of a shop.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-979)]
    [JsonProperty("longitude", Order = -979)]
    public string? Longitude { get; set; }
    /// <summary>
    /// Whether SMS marketing has been enabled on the shop's checkout configuration settings
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-947)]
    [JsonProperty("marketing_sms_consent_enabled_at_checkout", Order = -947)]
    public bool? MarketingSmsConsentEnabledAtCheckout { get; set; }
    /// <summary>
    /// A string representing the way currency is formatted when the currency isn't specified.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-978)]
    [JsonProperty("money_format", Order = -978)]
    public string? MoneyFormat { get; set; }

    /// <summary>
    /// A string representing the way currency is formatted in email notifications when the currency isn't specified.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-977)]
    [JsonProperty("money_in_emails_format", Order = -977)]
    public string? MoneyInEmailsFormat { get; set; }

    /// <summary>
    /// A string representing the way currency is formatted when the currency is specified.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-976)]
    [JsonProperty("money_with_currency_format", Order = -976)]
    public string? MoneyWithCurrencyFormat { get; set; }


    /// <summary>
    /// A string representing the way currency is formatted in email notifications when the currency is specified.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-975)]
    [JsonProperty("money_with_currency_in_emails_format", Order = -975)]
    public string? MoneyWithCurrencyInEmailsFormat { get; set; }




    /// <summary>
    /// Whether multi-location is enabled
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-974)]
    [JsonProperty("multi_location_enabled", Order = -974)]
    public bool? MultiLocationEnabled { get; set; }

    /// <summary>
    /// The shop's 'myshopify.com' domain.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-971)]
    [JsonProperty("myshopify_domain", Order = -971)]
    public string? MyShopifyDomain { get; set; }

    /// <summary>
    /// The name of the shop.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-970)]
    [JsonProperty("name", Order = -970)]
    public string? Name { get; set; }

    /// <summary>
    /// Indicates whether the Storefront password protection is enabled.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-967)]
    [JsonProperty("password_enabled", Order = -967)]
    public bool? PasswordEnabled { get; set; }

    /// <summary>
    /// The contact phone number for the shop.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-966)]
    [JsonProperty("phone", Order = -966)]
    public string? Phone { get; set; }

    /// <summary>
    /// The display name of the Shopify plan the shop is on.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-968)]
    [JsonProperty("plan_display_name", Order = -968)]
    public string? PlanDisplayName { get; set; }

    /// <summary>
    /// The name of the Shopify plan the shop is on.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-969)]
    [JsonProperty("plan_name", Order = -969)]
    public string? PlanName { get; set; }


    /// <summary>
    /// Whether the pre-launch page is enabled on the online storefront.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-973)]
    [JsonProperty("pre_launch_enabled", Order = -973)]
    public bool? PreLaunchEnabled { get; set; }

    /// <summary>
    /// The shop's primary locale.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-965)]
    [JsonProperty("primary_locale", Order = -965)]
    public string? PrimaryLocale { get; set; }

    /// <summary>
    /// The default location of the shop
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-949)]
    [JsonProperty("primary_location_id", Order = -949)]
    public long? PrimaryLocationId { get; set; }

    /// <summary>
    /// The shop's normalized province or state name.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-964)]
    [JsonProperty("province", Order = -964)]
    public string? Province { get; set; }

    /// <summary>
    /// The two-letter code for the shop's province or state.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-963)]
    [JsonProperty("province_code", Order = -963)]
    public string? ProvinceCode { get; set; }


    /// <summary>
    /// Whether the shop requires an extra Shopify Payments agreement.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-972)]
    [JsonProperty("requires_extra_payments_agreement", Order = -972)]
    public bool? RequiresExtraPaymentsAgreement { get; set; }

    /// <summary>
    /// Indicates whether the shop has any outstanding setup steps or not.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-952)]
    [JsonProperty("setup_required", Order = -952)]
    public bool? SetupRequired { get; set; }

    /// <summary>
    /// A list of countries the shop ships products to, separated by a comma.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-962)]
    [JsonProperty("ships_to_countries", Order = -962)]
    public string? ShipsToCountries { get; set; }

    /// <summary>
    /// The username of the shop owner.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-961)]
    [JsonProperty("shop_owner", Order = -961)]
    public string? ShopOwner { get; set; }

    /// <summary>
    /// Unkown. Shopify documentation does not currently indicate what this property actually is.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-960)]
    [JsonProperty("source", Order = -960)]
    public string? Source { get; set; }

    /// <summary>
    /// The setting for whether applicable taxes are included in product prices.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-958)]
    [JsonProperty("taxes_included", Order = -958)]
    public bool? TaxesIncluded { get; set; }

    /// <summary>
    /// Specifies whether or not taxes were charged for shipping.
    /// </summary>
    /// <remarks>Although the Shopify docs don't indicate this, it's possible for the value to be null.</remarks>
    [System.Text.Json.Serialization.JsonPropertyOrder(-959)]
    [JsonProperty("tax_shipping", Order = -959)]
    public bool? TaxShipping { get; set; }

    /// <summary>
    /// The name of the timezone the shop is in.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-956)]
    [JsonProperty("timezone", Order = -956)]
    public string? Timezone { get; set; }

    /// <summary>
    /// Whether transactional SMS sent by Shopify are disabled on the shop's online store
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-948)]
    [JsonProperty("transactional_sms_disabled", Order = -948)]
    public bool? TransactionalSmsDisabled { get; set; }

    /// <summary>
    /// The date and time when the shop was last updated.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-950)]
    [JsonProperty("updated_at", Order = -950)]
    public DateTimeOffset? UpdatedAt { get; set; }

    /// <summary>
    /// The default unit of weight measurement
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-951)]
    [JsonProperty("weight_unit", Order = -951)]
    public string? WeightUnit { get; set; }

    /// <summary>
    /// The zip or postal code of the shop's address.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-954)]
    [JsonProperty("zip", Order = -954)]
    public string? Zip { get; set; }
}