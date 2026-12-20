// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify price rule.</summary>
public class PriceRule : ShopifyObject
{
    /**
     * The number of times the discount can be allocated on the cart - if eligible. For example a Buy 1 hat Get 1 hat
     * for free discount can be applied 3 times on a cart having more than 6 hats, where maximum of 3 hats get
     * discounted - if the allocation_limit is 3. Empty (null) allocation_limit means unlimited number of allocations.
     */
    [System.Text.Json.Serialization.JsonPropertyOrder(-991)]
    [JsonProperty("allocation_limit", Order = -991)]
    public int? AllocationLimit { get; set; }

    /**
    * The allocation method of the price rule.
    * With an allocation method of each, the discount will be applied to each of the entitled items. For example, for a price rule that take $15 off, each entitled line item in a checkout will be discounted by $15.
    * With an allocation method of across, the calculated discount amount will be applied across the entitled items.For example, for a price rule that takes $15 off, the discount will be applied across all the entitled items.
    * Currently, if TargetType is shipping_line, then only each is accepted. Known values are "across" or "each".
    */
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("allocation_method", Order = -997)]
    public string? AllocationMethod { get; set; }

    /**
    * The date and time the object was created.
    */
    [System.Text.Json.Serialization.JsonPropertyOrder(-988)]
    [JsonProperty("created_at", Order = -988)]
    public DateTimeOffset? CreatedAt { get; set; }

    /// <summary>
    /// A list of customer segment IDs. For the price rule to be applicable, the customer must be in the group of
    /// customers matching a customer segment. If this is populated, then <see cref="PrerequisiteCustomerIds"/>
    /// must be empty.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-977)]
    [JsonProperty("customer_segment_prerequisite_ids", DefaultValueHandling = DefaultValueHandling.IgnoreAndPopulate, Order = -977)]
    public IEnumerable<long>? CustomerSegmentPrerequisiteIds { get; set; }

    /**
    * The customer selection for the price rule.A customer selection of all means there are no restrictions
    * on who's eligible for the price rule. Known values are "all" or "prerequisite".
    */
    [System.Text.Json.Serialization.JsonPropertyOrder(-992)]
    [JsonProperty("customer_selection", Order = -992)]
    public string? CustomerSelection { get; set; }

    /**
    * The date and time when the price rule ends.Must be after starts_at.
    */
    [System.Text.Json.Serialization.JsonPropertyOrder(-989)]
    [JsonProperty("ends_at", Order = -989)]
    public DateTimeOffset? EndsAt { get; set; }

    /**
    * A list of entitled collection ids. Cannot be used in combination with entitled_product_ids nor
    * entitled_variant_ids. entitled_collection_ids can only be used in conjunction with target_typeset to line_item and
    * target_selection set to entitled
    */
    [System.Text.Json.Serialization.JsonPropertyOrder(-984)]
    [JsonProperty("entitled_collection_ids", DefaultValueHandling = DefaultValueHandling.IgnoreAndPopulate, Order = -984)]
    public IEnumerable<long>? EntitledCollectionIds { get; set; }

    /**
    * A list of shipping country ids. entitled_country_ids can only be used in conjunction with target_type set to
    * shipping_line and target_selection set to entitled.
    */
    [System.Text.Json.Serialization.JsonPropertyOrder(-983)]
    [JsonProperty("entitled_country_ids", DefaultValueHandling = DefaultValueHandling.IgnoreAndPopulate, Order = -983)]
    public IEnumerable<long>? EntitledCountryIds { get; set; }

    /**
    * A list of entitled product ids.Can be used in combination with entitled_variant_ids. entitled_product_ids can
    * only be used in conjunction with target_type set to line_item if and target_selection set to entitled
    */
    [System.Text.Json.Serialization.JsonPropertyOrder(-986)]
    [JsonProperty("entitled_product_ids", DefaultValueHandling = DefaultValueHandling.IgnoreAndPopulate, Order = -986)]
    public IEnumerable<long>? EntitledProductIds { get; set; }

    /**
    * A list of entitled product variant ids. Can be used in combination with entitled_product_ids.
    * entitled_variant_ids can only be used in conjunction with target_type set to line_item if and target_selection set to
    * entitled
    */
    [System.Text.Json.Serialization.JsonPropertyOrder(-985)]
    [JsonProperty("entitled_variant_ids", DefaultValueHandling = DefaultValueHandling.IgnoreAndPopulate, Order = -985)]
    public IEnumerable<long>? EntitledVariantIds { get; set; }

    /**
    * The price rule can only be used once per customer (tracked by customer id).
    */
    [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
    [JsonProperty("once_per_customer", Order = -994)]
    public bool? OncePerCustomer { get; set; }

    /// <summary>
    /// List of collection ids that will be a prerequisites for a Buy X Get Y discount. According to Shopify,
    /// this can only be used when the following conditions are true:
    /// <list type="bullet">
    ///   <item>
    ///     <see cref="TargetType"/> is set to <c>"line_item"</c>,
    ///   </item>
    ///   <item>
    ///     <see cref="TargetSelection" /> is set to <c>"entitled"</c>,
    ///   </item>
    ///   <item>
    ///     <see cref="AllocationMethod" /> is set to <c>"each"</c> and
    ///   </item>
    ///   <item>
    ///     <see cref="PrerequisiteToEntitlementQuantityRatio"/> is defined.
    ///   </item>
    /// </list>
    /// Caution: according to Shopify, this cannot be used in combination with either <see cref="PrerequisiteProductIds"/>
    /// or <see cref="PrerequisiteVariantIds"/>.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-973)]
    [JsonProperty("prerequisite_collection_ids", DefaultValueHandling = DefaultValueHandling.IgnoreAndPopulate, Order = -973)]
    public IEnumerable<object>? PrerequisiteCollectionIds { get; set; }

    /**
    * A list of prerequisite customer ids. For the price rule to be applicable,
    * the customer applying the price rule must be in the group of customers specified.
    */
    [System.Text.Json.Serialization.JsonPropertyOrder(-982)]
    [JsonProperty("prerequisite_customer_ids", DefaultValueHandling = DefaultValueHandling.IgnoreAndPopulate, Order = -982)]
    public IEnumerable<long>? PrerequisiteCustomerIds { get; set; }

    /// <summary>
    /// List of product ids that will be a prerequisites for a Buy X Get Y type discount. According to Shopify,
    /// this can only be used when the following conditions are true:
    /// <list type="bullet">
    ///   <item>
    ///     <see cref="TargetType"/> is set to <c>"line_item"</c>,
    ///   </item>
    ///   <item>
    ///     <see cref="TargetSelection" /> is set to <c>"entitled"</c>,
    ///   </item>
    ///   <item>
    ///     <see cref="AllocationMethod" /> is set to <c>"each"</c> and
    ///   </item>
    ///   <item>
    ///     <see cref="PrerequisiteToEntitlementQuantityRatio"/> is defined.
    ///   </item>
    /// </list>
    /// Caution: according to Shopify, if a product variant is included in <see cref="PrerequisiteVariantIds"/>,
    /// then this can't include the ID of the product associated with that variant.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-975)]
    [JsonProperty("prerequisite_product_ids", DefaultValueHandling = DefaultValueHandling.IgnoreAndPopulate, Order = -975)]
    public IEnumerable<long>? PrerequisiteProductIds { get; set; }

    /**
    * Prerequisite cart quantity range.
    */
    [System.Text.Json.Serialization.JsonPropertyOrder(-979)]
    [JsonProperty("prerequisite_quantity_range", DefaultValueHandling = DefaultValueHandling.Ignore, Order = -979)]
    public PrerequisiteQuantityRange? PrerequisiteQuantityRange { get; set; }

    /**
    * A list of prerequisite customer saved search ids. For the price rule to be applicable,
    * the customer applying the price rule must be in the group of customers matching the customer saved searches.
    */
    [System.Text.Json.Serialization.JsonPropertyOrder(-978)]
    [JsonProperty("prerequisite_saved_search_ids", DefaultValueHandling = DefaultValueHandling.IgnoreAndPopulate, Order = -978)]
    public IEnumerable<long>? PrerequisiteSavedSearchIds { get; set; }

    /**
    * Prerequisite shipping cost range.Can only be used when target_type is shipping_line.
    */
    [System.Text.Json.Serialization.JsonPropertyOrder(-980)]
    [JsonProperty("prerequisite_shipping_price_range", DefaultValueHandling = DefaultValueHandling.Ignore, Order = -980)]
    public PrerequisiteValueRange? PrerequisiteShippingPriceRange { get; set; }

    /**
    * Prerequisite cart subtotal range.
    */
    [System.Text.Json.Serialization.JsonPropertyOrder(-981)]
    [JsonProperty("prerequisite_subtotal_range", DefaultValueHandling = DefaultValueHandling.Ignore, Order = -981)]
    public PrerequisiteValueRange? PrerequisiteSubtotalRange { get; set; }

    /// <summary>
    /// The prerequisite purchase for a Buy X Get Y discount.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-976)]
    [JsonProperty("prerequisite_to_entitlement_purchase", DefaultValueHandling = DefaultValueHandling.Ignore, Order = -976)]
    public PrerequisiteToEntitlementPurchase? PrerequisiteToEntitlementPurchase { get; set; }

    /// <summary>
    /// Buy/Get ratio for a Buy X Get Y discount. <see cref="AnointedAutomation.Shopify.PrerequisiteToEntitlementQuantityRatio.PrerequisiteQuantity "/>
    /// defines the necessary 'buy' quantity and <see cref="AnointedAutomation.Shopify.PrerequisiteToEntitlementQuantityRatio.EntitledQuantity "/>
    /// defines the offered 'get' quantity. According to Shopify, this can only be used when the following conditions
    /// are true:
    ///
    /// <list type="bullet">
    ///   <item>
    ///     <see cref="ValueType"/> is set to <c>"percentage"</c>,
    ///   </item>
    ///   <item>
    ///     <see cref="TargetType"/> is set to <c>"line_item"</c>,
    ///   </item>
    ///   <item>
    ///     <see cref="TargetSelection" /> is set to <c>"entitled"</c>,
    ///   </item>
    ///   <item>
    ///     <see cref="AllocationMethod" /> is set to <c>"each"</c>,
    ///   </item>
    ///   <item>
    ///     <see cref="PrerequisiteProductIds"/> or <see cref="PrerequisiteVariantIds" /> or <see cref="PrerequisiteCollectionIds" /> are defined and
    ///   </item>
    ///   <item>
    ///     <see cref="EntitledProductIds"/> or <see cref="EntitledVariantIds" /> or <see cref="EntitledCollectionIds" /> are defined.
    ///   </item>
    /// </list>
    /// Caution: according to Shopify, this cannot be used in combination with <see cref="PrerequisiteSubtotalRange" /> or <see cref="PrerequisiteQuantityRange" /> or <see cref="PrerequisiteShippingPriceRange" />.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-972)]
    [JsonProperty("prerequisite_to_entitlement_quantity_ratio", DefaultValueHandling = DefaultValueHandling.Ignore, Order = -972)]
    public PrerequisiteToEntitlementQuantityRatio? PrerequisiteToEntitlementQuantityRatio { get; set; }

    /// <summary>
    /// List of variant ids that will be a prerequisites for a Buy X Get Y type discount. According to Shopify,
    /// this can only be used when the following conditions are true:
    /// <list type="bullet">
    ///   <item>
    ///     <see cref="TargetType"/> is set to <c>"line_item"</c>,
    ///   </item>
    ///   <item>
    ///     <see cref="TargetSelection" /> is set to <c>"entitled"</c>,
    ///   </item>
    ///   <item>
    ///     <see cref="AllocationMethod" /> is set to <c>"each"</c> and
    ///   </item>
    ///   <item>
    ///     <see cref="PrerequisiteToEntitlementQuantityRatio"/> is defined.
    ///   </item>
    /// </list>
    /// Caution: according to Shopify, if a product is included in <see cref="PrerequisiteProductIds"/>, then this
    /// can't include the ID of any variants associated with that product.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-974)]
    [JsonProperty("prerequisite_variant_ids", DefaultValueHandling = DefaultValueHandling.IgnoreAndPopulate, Order = -974)]
    public IEnumerable<long>? PrerequisiteVariantIds { get; set; }

    /**
    * The date and time when the price rule starts.
    */
    [System.Text.Json.Serialization.JsonPropertyOrder(-990)]
    [JsonProperty("starts_at", Order = -990)]
    public DateTimeOffset? StartsAt { get; set; }

    /**
    * The target selection method of the price rule. Use all to apply the discount to all line items
    * in the checkout and use entitled to apply to selected entitlements. Known values are "all" or "entitled".
    */
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("target_selection", Order = -998)]
    public string? TargetSelection { get; set; }

    /**
    * The target type the price rule applies to. Known values are "line_item" or "shipping_line".
    */
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("target_type", Order = -999)]
    public string? TargetType { get; set; }

    /**
    * The title of the price rule.
    */
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("title", Order = -1000)]
    public string? Title { get; set; }

    /**
    * The date and time the object was last updated.
    */
    [System.Text.Json.Serialization.JsonPropertyOrder(-987)]
    [JsonProperty("updated_at", Order = -987)]
    public DateTimeOffset? UpdatedAt { get; set; }

    /**
    * The maximum number of times the price rule can be used, per discount code.
    */
    [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
    [JsonProperty("usage_limit", Order = -993)]
    public long? UsageLimit { get; set; }

    /**
    * The value of the price rule. If target_type is shipping_line, then only -100 is accepted.
    * It's important to note that when discounting a resource, the value must be a negative number.
    */
    [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
    [JsonProperty("value", Order = -995)]
    public decimal Value { get; set; }

    /**
    * The value type of the price rule. If target_type is shipping_line then only percentage is accepted. Known values are "fixed_amount" or "percentage".
    */
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("value_type", Order = -996)]
    public string? ValueType { get; set; }
}