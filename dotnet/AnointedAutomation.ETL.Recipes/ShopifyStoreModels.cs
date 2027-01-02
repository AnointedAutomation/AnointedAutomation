// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text.Json.Serialization;
using AnointedAutomation.Reconciliation;

namespace AnointedAutomation.ETL.Recipes
{
    /// <summary>How a recipe run applies or previews its plan.</summary>
    public enum ShopifyStoreRecipeMode
    {
        /// <summary>The mode was not set.</summary>
        Unknown = 0,
        /// <summary>Read headers and profile inputs without mapping.</summary>
        Preview = 1,
        /// <summary>Map, validate and report created, updated and rejected items without writing.</summary>
        DryRun = 2,
        /// <summary>Write the approved plan to the target and its artifacts.</summary>
        Apply = 3
    }

    /// <summary>The outcome of one idempotent target write.</summary>
    public enum ShopifyStoreWriteOutcome
    {
        /// <summary>The outcome was not set.</summary>
        Unknown = 0,
        /// <summary>A new target record was created.</summary>
        Created = 1,
        /// <summary>An existing target record changed and was updated.</summary>
        Updated = 2,
        /// <summary>The target already held the identical record.</summary>
        Unchanged = 3
    }

    /// <summary>Stable kebab-case rejection reasons, one per rejected source row.</summary>
    public static class ShopifyStoreRejectionReasons
    {
        /// <summary>A collection id repeats; the later row is rejected.</summary>
        public const string DuplicateCollectionId = "duplicate-collection-id";

        /// <summary>A customer email repeats; the later row is rejected.</summary>
        public const string DuplicateCustomerEmail = "duplicate-customer-email";

        /// <summary>A customer id repeats; the later row is rejected.</summary>
        public const string DuplicateCustomerId = "duplicate-customer-id";

        /// <summary>An order id repeats; the later row is rejected.</summary>
        public const string DuplicateOrder = "duplicate-order";

        /// <summary>An old URL path is already used by another item.</summary>
        public const string DuplicatePath = "duplicate-path";

        /// <summary>A SKU repeats; the later row is rejected.</summary>
        public const string DuplicateSku = "duplicate-sku";

        /// <summary>Two variants of one product share the same option name/value combination.</summary>
        public const string DuplicateVariantCombination = "duplicate-variant-combination";

        /// <summary>A variant's option names differ from the product's earlier rows.</summary>
        public const string InconsistentOptions = "inconsistent-options";

        /// <summary>A variant's product title or old path differs from the product's earlier rows.</summary>
        public const string InconsistentProduct = "inconsistent-product";

        /// <summary>A customer address is partially filled.</summary>
        public const string InvalidAddress = "invalid-address";

        /// <summary>A marketing consent value is not one of the recipe's explicit values.</summary>
        public const string InvalidConsent = "invalid-consent";

        /// <summary>A currency is not three uppercase ASCII letters.</summary>
        public const string InvalidCurrency = "invalid-currency";

        /// <summary>An email address does not match the email format.</summary>
        public const string InvalidEmail = "invalid-email";

        /// <summary>A field has an invalid format.</summary>
        public const string InvalidFormat = "invalid-format";

        /// <summary>A handle is empty after slugging.</summary>
        public const string InvalidHandle = "invalid-handle";

        /// <summary>An image URL is not a valid http or https image URL.</summary>
        public const string InvalidImage = "invalid-image";

        /// <summary>An inventory quantity is not a valid 32-bit integer.</summary>
        public const string InvalidInventory = "invalid-inventory";

        /// <summary>An option pair has a name without a value or a value without a name.</summary>
        public const string InvalidOption = "invalid-option";

        /// <summary>An order date cannot be parsed as an ISO 8601 date.</summary>
        public const string InvalidOrderDate = "invalid-order-date";

        /// <summary>An order has no accepted line items.</summary>
        public const string InvalidOrderItems = "invalid-order-items";

        /// <summary>An old URL path does not start with a slash.</summary>
        public const string InvalidPath = "invalid-path";

        /// <summary>A price or total is not a valid non-negative decimal.</summary>
        public const string InvalidPrice = "invalid-price";

        /// <summary>An order item quantity is not a positive whole number.</summary>
        public const string InvalidQuantity = "invalid-quantity";

        /// <summary>The DataMapper mapping failed for the row.</summary>
        public const string MappingFailed = "mapping-failed";

        /// <summary>A required field is missing, empty or whitespace.</summary>
        public const string MissingField = "missing-field";

        /// <summary>A product exceeds the recipe's option count limit.</summary>
        public const string OptionLimit = "option-limit";

        /// <summary>An option exceeds the recipe's distinct value limit.</summary>
        public const string OptionValueLimit = "option-value-limit";

        /// <summary>A field value is outside its allowed range.</summary>
        public const string OutOfRange = "out-of-range";

        /// <summary>An order names a customer id that no accepted customer has.</summary>
        public const string UnknownCustomer = "unknown-customer";

        /// <summary>An order item names an order id that no accepted order has.</summary>
        public const string UnknownOrder = "unknown-order";

        /// <summary>A product exceeds the recipe's variant count limit.</summary>
        public const string VariantLimit = "variant-limit";
    }

    /// <summary>One Shopify product option and its distinct values in first-seen order.</summary>
    public sealed class ShopifyProductOption
    {
        /// <summary>Creates a product option.</summary>
        /// <param name="name">The option name, for example Color.</param>
        /// <param name="values">The distinct option values in first-seen order.</param>
        public ShopifyProductOption(string name, IReadOnlyList<string> values)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A product option name must not be blank.", nameof(name));
            }

            if (values == null)
            {
                throw new ArgumentNullException(nameof(values));
            }

            List<string> copiedValues = new List<string>(values.Count);
            for (int index = 0; index < values.Count; index++)
            {
                string value = values[index];
                if (string.IsNullOrWhiteSpace(value))
                {
                    throw new ArgumentException("A product option value must not be blank.", nameof(values));
                }

                copiedValues.Add(value);
            }

            Name = name;
            Values = copiedValues.AsReadOnly();
        }

        /// <summary>Gets the option name.</summary>
        public string Name { get; }

        /// <summary>Gets the distinct option values in first-seen order.</summary>
        public IReadOnlyList<string> Values { get; }
    }

    /// <summary>One option name and value of a product variant, in product option order.</summary>
    public sealed class ShopifyVariantOption
    {
        /// <summary>Creates a variant option value.</summary>
        /// <param name="name">The option name.</param>
        /// <param name="value">The option value.</param>
        public ShopifyVariantOption(string name, string value)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A variant option name must not be blank.", nameof(name));
            }

            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("A variant option value must not be blank.", nameof(value));
            }

            Name = name;
            Value = value;
        }

        /// <summary>Gets the option name.</summary>
        public string Name { get; }

        /// <summary>Gets the option value.</summary>
        public string Value { get; }
    }

    /// <summary>One image of a migrated product.</summary>
    public sealed class ShopifyProductImage
    {
        /// <summary>Creates a product image.</summary>
        /// <param name="url">The absolute http or https image URL.</param>
        /// <param name="altText">The optional alt text.</param>
        /// <param name="position">The 1-based image position.</param>
        public ShopifyProductImage(string url, string? altText, int position)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                throw new ArgumentException("An image URL must not be blank.", nameof(url));
            }

            if (position < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(position), "An image position must be at least 1.");
            }

            Url = url;
            AltText = altText;
            Position = position;
        }

        /// <summary>Gets the optional alt text.</summary>
        public string? AltText { get; }

        /// <summary>Gets the 1-based image position.</summary>
        public int Position { get; }

        /// <summary>Gets the absolute http or https image URL.</summary>
        public string Url { get; }
    }

    /// <summary>One sellable variant of a migrated product.</summary>
    public sealed class ShopifyProductVariant
    {
        /// <summary>Creates a product variant.</summary>
        /// <param name="sku">The non-blank SKU.</param>
        /// <param name="price">The non-negative price in the store currency.</param>
        /// <param name="compareAtPrice">The optional non-negative compare-at price.</param>
        /// <param name="barcode">The optional barcode.</param>
        /// <param name="inventoryQuantity">The whole-unit inventory quantity.</param>
        /// <param name="optionValues">The option name/value pairs in product option order.</param>
        public ShopifyProductVariant(
            string sku,
            decimal price,
            decimal? compareAtPrice,
            string? barcode,
            int inventoryQuantity,
            IReadOnlyList<ShopifyVariantOption> optionValues)
        {
            if (string.IsNullOrWhiteSpace(sku))
            {
                throw new ArgumentException("A variant SKU must not be blank.", nameof(sku));
            }

            if (price < 0m)
            {
                throw new ArgumentOutOfRangeException(nameof(price), "A variant price must not be negative.");
            }

            if (compareAtPrice.HasValue && compareAtPrice.Value < 0m)
            {
                throw new ArgumentOutOfRangeException(nameof(compareAtPrice), "A compare-at price must not be negative.");
            }

            if (optionValues == null)
            {
                throw new ArgumentNullException(nameof(optionValues));
            }

            List<ShopifyVariantOption> copied = new List<ShopifyVariantOption>(optionValues.Count);
            for (int index = 0; index < optionValues.Count; index++)
            {
                ShopifyVariantOption option = optionValues[index];
                if (option == null)
                {
                    throw new ArgumentException("The option values contain a null entry.", nameof(optionValues));
                }

                copied.Add(option);
            }

            Sku = sku;
            Price = price;
            CompareAtPrice = compareAtPrice;
            Barcode = barcode;
            InventoryQuantity = inventoryQuantity;
            OptionValues = copied.AsReadOnly();
        }

        /// <summary>Gets the optional barcode.</summary>
        public string? Barcode { get; }

        /// <summary>Gets the optional compare-at price.</summary>
        public decimal? CompareAtPrice { get; }

        /// <summary>Gets the whole-unit inventory quantity.</summary>
        public int InventoryQuantity { get; }

        /// <summary>Gets the option name/value pairs in product option order.</summary>
        public IReadOnlyList<ShopifyVariantOption> OptionValues { get; }

        /// <summary>Gets the non-negative price in the store currency.</summary>
        public decimal Price { get; }

        /// <summary>Gets the non-blank SKU.</summary>
        public string Sku { get; }
    }

    /// <summary>A migrated Shopify product with its options, variants and images.</summary>
    public sealed class ShopifyProduct
    {
        /// <summary>A parameter-object overload that groups every constructor argument.</summary>
        /// <param name="parameters">The grouped constructor arguments.</param>
        public ShopifyProduct(
            (string SourceId,
            string Title,
            string OldPath,
            string Handle,
            string? Vendor,
            string? ProductType,
            IReadOnlyList<ShopifyProductOption> Options,
            IReadOnlyList<ShopifyProductVariant> Variants,
            IReadOnlyList<ShopifyProductImage> Images) parameters)
            : this(
                parameters.SourceId,
                parameters.Title,
                parameters.OldPath,
                parameters.Handle,
                parameters.Vendor,
                parameters.ProductType,
                parameters.Options,
                parameters.Variants,
                parameters.Images)
        {
        }

        /// <summary>Creates a product.</summary>
        /// <param name="sourceId">The stable source product id.</param>
        /// <param name="title">The product title.</param>
        /// <param name="oldPath">The old product path used to build a redirect.</param>
        /// <param name="handle">The new Shopify handle.</param>
        /// <param name="vendor">The optional vendor.</param>
        /// <param name="productType">The optional product type.</param>
        /// <param name="options">The product options in order.</param>
        /// <param name="variants">The accepted variants in order.</param>
        /// <param name="images">The accepted images in order.</param>
        public ShopifyProduct(
            string sourceId,
            string title,
            string oldPath,
            string handle,
            string? vendor,
            string? productType,
            IReadOnlyList<ShopifyProductOption> options,
            IReadOnlyList<ShopifyProductVariant> variants,
            IReadOnlyList<ShopifyProductImage> images)
        {
            if (string.IsNullOrWhiteSpace(sourceId))
            {
                throw new ArgumentException("A product source id must not be blank.", nameof(sourceId));
            }

            if (string.IsNullOrWhiteSpace(title))
            {
                throw new ArgumentException("A product title must not be blank.", nameof(title));
            }

            if (string.IsNullOrWhiteSpace(handle))
            {
                throw new ArgumentException("A product handle must not be blank.", nameof(handle));
            }

            if (string.IsNullOrWhiteSpace(oldPath))
            {
                throw new ArgumentException("An old product path must not be blank.", nameof(oldPath));
            }

            SourceId = sourceId;
            Title = title;
            OldPath = oldPath;
            Handle = handle;
            Vendor = vendor;
            ProductType = productType;
            Options = CopyObjects(options, nameof(options));
            Variants = CopyObjects(variants, nameof(variants));
            Images = CopyObjects(images, nameof(images));
        }

        /// <summary>Gets the new Shopify handle.</summary>
        public string Handle { get; }

        /// <summary>Gets the accepted images in order.</summary>
        public IReadOnlyList<ShopifyProductImage> Images { get; }

        /// <summary>Gets the old product path used to build a redirect.</summary>
        public string OldPath { get; }

        /// <summary>Gets the product options in order.</summary>
        public IReadOnlyList<ShopifyProductOption> Options { get; }

        /// <summary>Gets the optional product type.</summary>
        public string? ProductType { get; }

        /// <summary>Gets the stable source product id.</summary>
        public string SourceId { get; }

        /// <summary>Gets the product title.</summary>
        public string Title { get; }

        /// <summary>Gets the accepted variants in order.</summary>
        public IReadOnlyList<ShopifyProductVariant> Variants { get; }

        /// <summary>Gets the optional vendor.</summary>
        public string? Vendor { get; }

        private static IReadOnlyList<T> CopyObjects<T>(IReadOnlyList<T> source, string parameterName)
            where T : class
        {
            if (source == null)
            {
                throw new ArgumentNullException(parameterName);
            }

            List<T> copied = new List<T>(source.Count);
            for (int index = 0; index < source.Count; index++)
            {
                T item = source[index];
                if (item == null)
                {
                    throw new ArgumentException("The list contains a null entry.", parameterName);
                }

                copied.Add(item);
            }

            return copied.AsReadOnly();
        }
    }

    /// <summary>One postal address of a migrated customer.</summary>
    public sealed class ShopifyAddress
    {
        /// <summary>Creates an address.</summary>
        /// <param name="address1">The street address.</param>
        /// <param name="address2">The optional second address line.</param>
        /// <param name="city">The city.</param>
        /// <param name="province">The optional province or state.</param>
        /// <param name="country">The country.</param>
        /// <param name="postalCode">The postal code.</param>
        public ShopifyAddress(string address1, string? address2, string city, string? province, string country, string postalCode)
        {
            if (string.IsNullOrWhiteSpace(address1))
            {
                throw new ArgumentException("An address line 1 must not be blank.", nameof(address1));
            }

            if (string.IsNullOrWhiteSpace(city))
            {
                throw new ArgumentException("An address city must not be blank.", nameof(city));
            }

            if (string.IsNullOrWhiteSpace(country))
            {
                throw new ArgumentException("An address country must not be blank.", nameof(country));
            }

            if (string.IsNullOrWhiteSpace(postalCode))
            {
                throw new ArgumentException("An address postal code must not be blank.", nameof(postalCode));
            }

            Address1 = address1;
            Address2 = address2;
            City = city;
            Province = province;
            Country = country;
            PostalCode = postalCode;
        }

        /// <summary>Gets the street address.</summary>
        public string Address1 { get; }

        /// <summary>Gets the optional second address line.</summary>
        public string? Address2 { get; }

        /// <summary>Gets the city.</summary>
        public string City { get; }

        /// <summary>Gets the country.</summary>
        public string Country { get; }

        /// <summary>Gets the postal code.</summary>
        public string PostalCode { get; }

        /// <summary>Gets the optional province or state.</summary>
        public string? Province { get; }
    }

    /// <summary>A migrated Shopify customer with explicit marketing consent and one optional address.</summary>
    public sealed class ShopifyCustomer
    {
        /// <summary>Creates a customer.</summary>
        /// <param name="sourceId">The stable source customer id.</param>
        /// <param name="email">The customer email.</param>
        /// <param name="firstName">The optional first name.</param>
        /// <param name="lastName">The optional last name.</param>
        /// <param name="phone">The optional phone number.</param>
        /// <param name="marketingConsent">True only when the source explicitly consented to marketing.</param>
        /// <param name="address">The optional address.</param>
        public ShopifyCustomer(
            string sourceId,
            string email,
            string? firstName,
            string? lastName,
            string? phone,
            bool marketingConsent,
            ShopifyAddress? address)
        {
            if (string.IsNullOrWhiteSpace(sourceId))
            {
                throw new ArgumentException("A customer source id must not be blank.", nameof(sourceId));
            }

            if (string.IsNullOrWhiteSpace(email))
            {
                throw new ArgumentException("A customer email must not be blank.", nameof(email));
            }

            SourceId = sourceId;
            Email = email;
            FirstName = firstName;
            LastName = lastName;
            Phone = phone;
            MarketingConsent = marketingConsent;
            Address = address;
        }

        /// <summary>Gets the optional address.</summary>
        public ShopifyAddress? Address { get; }

        /// <summary>Gets the customer email.</summary>
        public string Email { get; }

        /// <summary>Gets the optional first name.</summary>
        public string? FirstName { get; }

        /// <summary>Gets the optional last name.</summary>
        public string? LastName { get; }

        /// <summary>Gets whether the source explicitly consented to marketing.</summary>
        public bool MarketingConsent { get; }

        /// <summary>Gets the optional phone number.</summary>
        public string? Phone { get; }

        /// <summary>Gets the stable source customer id.</summary>
        public string SourceId { get; }
    }

    /// <summary>A migrated Shopify collection.</summary>
    public sealed class ShopifyCollection
    {
        /// <summary>Creates a collection.</summary>
        /// <param name="sourceId">The stable source collection id.</param>
        /// <param name="title">The collection title.</param>
        /// <param name="oldPath">The old collection path used to build a redirect.</param>
        /// <param name="handle">The new Shopify collection handle.</param>
        public ShopifyCollection(string sourceId, string title, string oldPath, string handle)
        {
            if (string.IsNullOrWhiteSpace(sourceId))
            {
                throw new ArgumentException("A collection source id must not be blank.", nameof(sourceId));
            }

            if (string.IsNullOrWhiteSpace(title))
            {
                throw new ArgumentException("A collection title must not be blank.", nameof(title));
            }

            if (string.IsNullOrWhiteSpace(oldPath))
            {
                throw new ArgumentException("An old collection path must not be blank.", nameof(oldPath));
            }

            if (string.IsNullOrWhiteSpace(handle))
            {
                throw new ArgumentException("A collection handle must not be blank.", nameof(handle));
            }

            SourceId = sourceId;
            Title = title;
            OldPath = oldPath;
            Handle = handle;
        }

        /// <summary>Gets the new Shopify collection handle.</summary>
        public string Handle { get; }

        /// <summary>Gets the old collection path used to build a redirect.</summary>
        public string OldPath { get; }

        /// <summary>Gets the stable source collection id.</summary>
        public string SourceId { get; }

        /// <summary>Gets the collection title.</summary>
        public string Title { get; }
    }

    /// <summary>One URL redirect from an old path to a new Shopify path.</summary>
    public sealed class ShopifyRedirect
    {
        /// <summary>Creates a redirect.</summary>
        /// <param name="oldPath">The old absolute path, starting with a slash.</param>
        /// <param name="newPath">The new absolute path, starting with a slash.</param>
        public ShopifyRedirect(string oldPath, string newPath)
        {
            if (string.IsNullOrWhiteSpace(oldPath) || oldPath[0] != '/')
            {
                throw new ArgumentException("An old path must start with a slash.", nameof(oldPath));
            }

            if (string.IsNullOrWhiteSpace(newPath) || newPath[0] != '/')
            {
                throw new ArgumentException("A new path must start with a slash.", nameof(newPath));
            }

            OldPath = oldPath;
            NewPath = newPath;
        }

        /// <summary>Gets the new absolute path.</summary>
        public string NewPath { get; }

        /// <summary>Gets the old absolute path.</summary>
        public string OldPath { get; }
    }

    /// <summary>One line item of an imported order history record.</summary>
    public sealed class ShopifyImportedOrderLine
    {
        /// <summary>Creates an imported order line.</summary>
        /// <param name="sku">The line SKU.</param>
        /// <param name="title">The optional line title.</param>
        /// <param name="quantity">The positive quantity.</param>
        /// <param name="unitPrice">The non-negative unit price.</param>
        public ShopifyImportedOrderLine(string sku, string? title, int quantity, decimal unitPrice)
        {
            if (string.IsNullOrWhiteSpace(sku))
            {
                throw new ArgumentException("An imported order line SKU must not be blank.", nameof(sku));
            }

            if (quantity < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(quantity), "An imported order line quantity must be at least 1.");
            }

            if (unitPrice < 0m)
            {
                throw new ArgumentOutOfRangeException(nameof(unitPrice), "An imported order line unit price must not be negative.");
            }

            Sku = sku;
            Title = title;
            Quantity = quantity;
            UnitPrice = unitPrice;
        }

        /// <summary>Gets the positive quantity.</summary>
        public int Quantity { get; }

        /// <summary>Gets the line SKU.</summary>
        public string Sku { get; }

        /// <summary>Gets the optional line title.</summary>
        public string? Title { get; }

        /// <summary>Gets the non-negative unit price.</summary>
        public decimal UnitPrice { get; }
    }

    /// <summary>
    /// An explicitly marked imported order history record. It is never written through a live order API; its
    /// status is always <c>imported</c> and <see cref="IsImported"/> is always true.
    /// </summary>
    public sealed class ShopifyImportedOrder
    {
        /// <summary>Creates an imported order history record.</summary>
        /// <param name="sourceOrderId">The stable source order id.</param>
        /// <param name="orderNumber">The source order number.</param>
        /// <param name="customerId">The accepted source customer id.</param>
        /// <param name="currency">The ISO 4217 order currency.</param>
        /// <param name="orderDateUtc">The UTC order date in ISO 8601 text.</param>
        /// <param name="total">The sum of line quantities times unit prices.</param>
        /// <param name="lines">The line items.</param>
        public ShopifyImportedOrder(
            string sourceOrderId,
            string orderNumber,
            string customerId,
            string currency,
            string orderDateUtc,
            decimal total,
            IReadOnlyList<ShopifyImportedOrderLine> lines)
        {
            if (string.IsNullOrWhiteSpace(sourceOrderId))
            {
                throw new ArgumentException("An order source id must not be blank.", nameof(sourceOrderId));
            }

            if (string.IsNullOrWhiteSpace(orderNumber))
            {
                throw new ArgumentException("An order number must not be blank.", nameof(orderNumber));
            }

            if (string.IsNullOrWhiteSpace(customerId))
            {
                throw new ArgumentException("An order customer id must not be blank.", nameof(customerId));
            }

            ShopifyStoreRecipeSpec.ValidateCurrency(currency, "currency");
            if (string.IsNullOrWhiteSpace(orderDateUtc))
            {
                throw new ArgumentException("An order date must not be blank.", nameof(orderDateUtc));
            }

            if (total < 0m)
            {
                throw new ArgumentOutOfRangeException(nameof(total), "An imported order total must not be negative.");
            }

            if (lines == null)
            {
                throw new ArgumentNullException(nameof(lines));
            }

            List<ShopifyImportedOrderLine> copied = new List<ShopifyImportedOrderLine>(lines.Count);
            for (int index = 0; index < lines.Count; index++)
            {
                ShopifyImportedOrderLine line = lines[index];
                if (line == null)
                {
                    throw new ArgumentException("The order lines contain a null entry.", nameof(lines));
                }

            copied.Add(line);
            }

            decimal lineItemsTotal = 0m;
            for (int index = 0; index < copied.Count; index++)
            {
                lineItemsTotal += copied[index].Quantity * copied[index].UnitPrice;
            }

            SourceOrderId = sourceOrderId;
            OrderNumber = orderNumber;
            CustomerId = customerId;
            Currency = currency;
            OrderDateUtc = orderDateUtc;
            Total = total;
            LineItems = copied.AsReadOnly();
            LineItemsTotal = lineItemsTotal;
            IsImported = true;
            Status = "imported";
        }

        /// <summary>Gets the ISO 4217 order currency.</summary>
        public string Currency { get; }

        /// <summary>Gets the accepted source customer id.</summary>
        public string CustomerId { get; }

        /// <summary>Gets whether this record is explicitly imported history; always true.</summary>
        public bool IsImported { get; }

        /// <summary>Gets the line items.</summary>
        public IReadOnlyList<ShopifyImportedOrderLine> LineItems { get; }

        /// <summary>Gets the sum of line quantities times unit prices.</summary>
        public decimal LineItemsTotal { get; }

        /// <summary>Gets the UTC order date in ISO 8601 text.</summary>
        public string OrderDateUtc { get; }

        /// <summary>Gets the source order number.</summary>
        public string OrderNumber { get; }

        /// <summary>Gets the stable source order id.</summary>
        public string SourceOrderId { get; }

        /// <summary>Gets the import status; always <c>imported</c>.</summary>
        public string Status { get; }

        /// <summary>Gets the source order total.</summary>
        public decimal Total { get; }
    }

    /// <summary>One source row that validation rejected, with its stable reason and detail.</summary>
    public sealed class ShopifyStoreRejection
    {
        /// <summary>Creates a rejection.</summary>
        /// <param name="entity">The input entity: product, collection, customer, order or orderItem.</param>
        /// <param name="sourceRow">The 1-based logical CSV row (the header is row 1).</param>
        /// <param name="sourceId">The best-known source id, or empty when absent.</param>
        /// <param name="reason">One of the stable <see cref="ShopifyStoreRejectionReasons"/> codes.</param>
        /// <param name="detail">A human-readable detail naming the field and problem.</param>
        public ShopifyStoreRejection(string entity, int sourceRow, string sourceId, string reason, string detail)
        {
            if (string.IsNullOrWhiteSpace(entity))
            {
                throw new ArgumentException("A rejection entity must not be blank.", nameof(entity));
            }

            if (sourceRow < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(sourceRow), "A rejection source row must be at least 1.");
            }

            if (sourceId == null)
            {
                throw new ArgumentNullException(nameof(sourceId));
            }

            if (string.IsNullOrWhiteSpace(reason))
            {
                throw new ArgumentException("A rejection reason must not be blank.", nameof(reason));
            }

            if (string.IsNullOrWhiteSpace(detail))
            {
                throw new ArgumentException("A rejection detail must not be blank.", nameof(detail));
            }

            Entity = entity;
            SourceRow = sourceRow;
            SourceId = sourceId;
            Reason = reason;
            Detail = detail;
        }

        /// <summary>Gets the human-readable detail.</summary>
        public string Detail { get; }

        /// <summary>Gets the input entity.</summary>
        public string Entity { get; }

        /// <summary>Gets the stable reason code.</summary>
        public string Reason { get; }

        /// <summary>Gets the best-known source id, or empty when absent.</summary>
        public string SourceId { get; }

        /// <summary>Gets the 1-based logical CSV row.</summary>
        public int SourceRow { get; }
    }

    /// <summary>A duplicate-review blocking bucket that was too large to score and was skipped.</summary>
    public sealed class ShopifyStoreSkippedBucket
    {
        /// <summary>Creates a skipped bucket record.</summary>
        /// <param name="entity">The input entity: product or customer.</param>
        /// <param name="key">The blocking key that produced the bucket.</param>
        /// <param name="size">The number of records in the bucket.</param>
        public ShopifyStoreSkippedBucket(string entity, string key, int size)
        {
            if (string.IsNullOrWhiteSpace(entity))
            {
                throw new ArgumentException("A skipped bucket entity must not be blank.", nameof(entity));
            }

            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("A skipped bucket key must not be blank.", nameof(key));
            }

            if (size < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(size), "A skipped bucket size must be at least 1.");
            }

            Entity = entity;
            Key = key;
            Size = size;
        }

        /// <summary>Gets the input entity.</summary>
        public string Entity { get; }

        /// <summary>Gets the blocking key.</summary>
        public string Key { get; }

        /// <summary>Gets the number of records in the bucket.</summary>
        public int Size { get; }
    }

    /// <summary>One possible duplicate found by the matching review; nothing is merged or rejected.</summary>
    public sealed class ShopifyStoreDuplicateCandidate
    {
        /// <summary>Creates a duplicate candidate.</summary>
        /// <param name="entity">The input entity: product or customer.</param>
        /// <param name="firstId">The first source id in ordinal order.</param>
        /// <param name="secondId">The second source id in ordinal order.</param>
        /// <param name="score">The match score in [0, 1].</param>
        public ShopifyStoreDuplicateCandidate(string entity, string firstId, string secondId, double score)
        {
            if (string.IsNullOrWhiteSpace(entity))
            {
                throw new ArgumentException("A duplicate candidate entity must not be blank.", nameof(entity));
            }

            if (string.IsNullOrWhiteSpace(firstId) || string.IsNullOrWhiteSpace(secondId))
            {
                throw new ArgumentException("Duplicate candidate ids must not be blank.", nameof(firstId));
            }

            if (!double.IsFinite(score) || score < 0.0 || score > 1.0)
            {
                throw new ArgumentOutOfRangeException(nameof(score), "A duplicate candidate score must be finite and in [0, 1].");
            }

            Entity = entity;
            FirstId = firstId;
            SecondId = secondId;
            Score = score;
        }

        /// <summary>Gets the input entity.</summary>
        public string Entity { get; }

        /// <summary>Gets the first source id in ordinal order.</summary>
        public string FirstId { get; }

        /// <summary>Gets the match score in [0, 1].</summary>
        public double Score { get; }

        /// <summary>Gets the second source id in ordinal order.</summary>
        public string SecondId { get; }
    }

    /// <summary>Counts for one entity of a recipe run.</summary>
    public sealed class ShopifyStoreEntitySummary
    {
        /// <summary>Creates an entity summary.</summary>
        /// <param name="sourceRows">The input data rows read.</param>
        /// <param name="accepted">The accepted entities.</param>
        /// <param name="rejected">The rejected input rows.</param>
        /// <param name="created">The records created, or that a dry-run would create.</param>
        /// <param name="updated">The records updated, or that a dry-run would update.</param>
        /// <param name="unchanged">The records identical on the target.</param>
        /// <param name="resumed">The records skipped because a checkpoint already held them.</param>
        public ShopifyStoreEntitySummary(int sourceRows, int accepted, int rejected, int created, int updated, int unchanged, int resumed)
        {
            SourceRows = sourceRows;
            Accepted = accepted;
            Rejected = rejected;
            Created = created;
            Updated = updated;
            Unchanged = unchanged;
            Resumed = resumed;
        }

        /// <summary>Gets the accepted entities.</summary>
        public int Accepted { get; }

        /// <summary>Gets the records created, or that a dry-run would create.</summary>
        public int Created { get; }

        /// <summary>Gets the rejected input rows.</summary>
        public int Rejected { get; }

        /// <summary>Gets the records skipped because a checkpoint already held them.</summary>
        public int Resumed { get; }

        /// <summary>Gets the input data rows read.</summary>
        public int SourceRows { get; }

        /// <summary>Gets the records identical on the target.</summary>
        public int Unchanged { get; }

        /// <summary>Gets the records updated, or that a dry-run would update.</summary>
        public int Updated { get; }
    }

    /// <summary>Counts for every entity of a recipe run.</summary>
    public sealed class ShopifyStoreRunSummary
    {
        /// <summary>Creates a run summary.</summary>
        /// <param name="products">The product counts.</param>
        /// <param name="customers">The customer counts.</param>
        /// <param name="orders">The order counts.</param>
        /// <param name="orderItems">The order item row counts.</param>
        /// <param name="collections">The collection counts.</param>
        /// <param name="redirects">The redirect counts.</param>
        /// <param name="acceptedVariants">The accepted variant count.</param>
        public ShopifyStoreRunSummary(
            ShopifyStoreEntitySummary products,
            ShopifyStoreEntitySummary customers,
            ShopifyStoreEntitySummary orders,
            ShopifyStoreEntitySummary orderItems,
            ShopifyStoreEntitySummary collections,
            ShopifyStoreEntitySummary redirects,
            int acceptedVariants)
        {
            if (products == null || customers == null || orders == null || orderItems == null || collections == null || redirects == null)
            {
                throw new ArgumentNullException(nameof(products), "Every entity summary must not be null.");
            }

            Products = products;
            Customers = customers;
            Orders = orders;
            OrderItems = orderItems;
            Collections = collections;
            Redirects = redirects;
            AcceptedVariants = acceptedVariants;
        }

        /// <summary>Gets the accepted variant count.</summary>
        public int AcceptedVariants { get; }

        /// <summary>Gets the collection counts.</summary>
        public ShopifyStoreEntitySummary Collections { get; }

        /// <summary>Gets the customer counts.</summary>
        public ShopifyStoreEntitySummary Customers { get; }

        /// <summary>Gets the order item row counts.</summary>
        public ShopifyStoreEntitySummary OrderItems { get; }

        /// <summary>Gets the order counts.</summary>
        public ShopifyStoreEntitySummary Orders { get; }

        /// <summary>Gets the product counts.</summary>
        public ShopifyStoreEntitySummary Products { get; }

        /// <summary>Gets the redirect counts.</summary>
        public ShopifyStoreEntitySummary Redirects { get; }

        /// <summary>Gets the total rejected input rows across every entity.</summary>
        public int RejectedRows
        {
            get
            {
                return Products.Rejected + Customers.Rejected + Orders.Rejected + OrderItems.Rejected + Collections.Rejected;
            }
        }
    }

    /// <summary>The read-only profile of one input file.</summary>
    public sealed class ShopifyStoreFileProfile
    {
        /// <summary>Creates a file profile.</summary>
        /// <param name="role">The input role: products, customers, orders, orderItems or collections.</param>
        /// <param name="fileName">The file name without its directory.</param>
        /// <param name="rowCount">The number of data rows, excluding the header.</param>
        /// <param name="headers">The source headers in column order.</param>
        /// <param name="mappedColumns">The logical field to source header map.</param>
        /// <param name="unmappedColumns">The source headers no logical field maps.</param>
        public ShopifyStoreFileProfile(
            string role,
            string fileName,
            int rowCount,
            IReadOnlyList<string> headers,
            IReadOnlyDictionary<string, string> mappedColumns,
            IReadOnlyList<string> unmappedColumns)
        {
            if (string.IsNullOrWhiteSpace(role))
            {
                throw new ArgumentException("A profile role must not be blank.", nameof(role));
            }

            if (string.IsNullOrWhiteSpace(fileName))
            {
                throw new ArgumentException("A profile file name must not be blank.", nameof(fileName));
            }

            if (rowCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(rowCount), "A profile row count must not be negative.");
            }

            if (headers == null || mappedColumns == null || unmappedColumns == null)
            {
                throw new ArgumentNullException(nameof(headers), "The profile columns must not be null.");
            }

            Role = role;
            FileName = fileName;
            RowCount = rowCount;
            Headers = new List<string>(headers).AsReadOnly();
            MappedColumns = new ReadOnlyDictionary<string, string>(new Dictionary<string, string>(mappedColumns, StringComparer.Ordinal));
            UnmappedColumns = new List<string>(unmappedColumns).AsReadOnly();
        }

        /// <summary>Gets the file name without its directory.</summary>
        public string FileName { get; }

        /// <summary>Gets the source headers in column order.</summary>
        public IReadOnlyList<string> Headers { get; }

        /// <summary>Gets the logical field to source header map.</summary>
        public IReadOnlyDictionary<string, string> MappedColumns { get; }

        /// <summary>Gets the input role.</summary>
        public string Role { get; }

        /// <summary>Gets the number of data rows, excluding the header.</summary>
        public int RowCount { get; }

        /// <summary>Gets the source headers no logical field maps.</summary>
        public IReadOnlyList<string> UnmappedColumns { get; }
    }

    /// <summary>The read-only preview profile of a recipe and its inputs.</summary>
    public sealed class ShopifyStoreProfile
    {
        /// <summary>Creates a profile.</summary>
        /// <param name="recipeVersion">The recipe contract version.</param>
        /// <param name="name">The recipe name.</param>
        /// <param name="sourcePlatform">The source platform.</param>
        /// <param name="recipeHash">The recipe content hash.</param>
        /// <param name="files">The per-file profiles.</param>
        /// <param name="inputFingerprints">The input file SHA-256 fingerprints by role.</param>
        public ShopifyStoreProfile(
            string recipeVersion,
            string name,
            string sourcePlatform,
            string recipeHash,
            IReadOnlyList<ShopifyStoreFileProfile> files,
            IReadOnlyDictionary<string, string> inputFingerprints)
        {
            if (string.IsNullOrWhiteSpace(recipeVersion) || string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(sourcePlatform) || string.IsNullOrWhiteSpace(recipeHash))
            {
                throw new ArgumentException("The profile recipe identity fields must not be blank.");
            }

            if (files == null || inputFingerprints == null)
            {
                throw new ArgumentNullException(nameof(files), "The profile files and fingerprints must not be null.");
            }

            RecipeVersion = recipeVersion;
            Name = name;
            SourcePlatform = sourcePlatform;
            RecipeHash = recipeHash;
            Files = new List<ShopifyStoreFileProfile>(files).AsReadOnly();
            InputFingerprints = new ReadOnlyDictionary<string, string>(new Dictionary<string, string>(inputFingerprints, StringComparer.Ordinal));
        }

        /// <summary>Gets the per-file profiles.</summary>
        public IReadOnlyList<ShopifyStoreFileProfile> Files { get; }

        /// <summary>Gets the input file SHA-256 fingerprints by role.</summary>
        public IReadOnlyDictionary<string, string> InputFingerprints { get; }

        /// <summary>Gets the recipe name.</summary>
        public string Name { get; }

        /// <summary>Gets the recipe content hash.</summary>
        public string RecipeHash { get; }

        /// <summary>Gets the recipe contract version.</summary>
        public string RecipeVersion { get; }

        /// <summary>Gets the source platform.</summary>
        public string SourcePlatform { get; }
    }

    /// <summary>The dry-run or apply report of a recipe run.</summary>
    public sealed class ShopifyStoreRunReport
    {
        /// <summary>A parameter-object overload that groups every constructor argument.</summary>
        /// <param name="parameters">The grouped constructor arguments.</param>
        public ShopifyStoreRunReport(
            (ShopifyStoreRecipeMode Mode,
            string PlanHash,
            string RecipeHash,
            ShopifyStoreRunSummary Summary,
            IReadOnlyList<ShopifyRedirect> Redirects,
            IReadOnlyList<ShopifyStoreRejection> Rejections,
            IReadOnlyList<ShopifyStoreDuplicateCandidate> DuplicateCandidates,
            ReconciliationResult Reconciliation,
            string SummaryCsv) parameters)
            : this(
                parameters.Mode,
                parameters.PlanHash,
                parameters.RecipeHash,
                parameters.Summary,
                parameters.Redirects,
                parameters.Rejections,
                parameters.DuplicateCandidates,
                parameters.Reconciliation,
                parameters.SummaryCsv)
        {
        }

        /// <summary>Creates a run report.</summary>
        /// <param name="mode">The run mode.</param>
        /// <param name="planHash">The SHA-256 plan hash binding recipe and input content.</param>
        /// <param name="recipeHash">The recipe content hash.</param>
        /// <param name="summary">The entity counts.</param>
        /// <param name="redirects">The full redirect list.</param>
        /// <param name="rejections">Every rejected row with its reason.</param>
        /// <param name="duplicateCandidates">The bounded fuzzy duplicate review candidates.</param>
        /// <param name="reconciliation">The order total reconciliation.</param>
        /// <param name="summaryCsv">The summary table rendered as RFC 4180 CSV.</param>
        public ShopifyStoreRunReport(
            ShopifyStoreRecipeMode mode,
            string planHash,
            string recipeHash,
            ShopifyStoreRunSummary summary,
            IReadOnlyList<ShopifyRedirect> redirects,
            IReadOnlyList<ShopifyStoreRejection> rejections,
            IReadOnlyList<ShopifyStoreDuplicateCandidate> duplicateCandidates,
            ReconciliationResult reconciliation,
            string summaryCsv)
        {
            if (mode == ShopifyStoreRecipeMode.Unknown)
            {
                throw new ArgumentException("A run report needs a known mode.", nameof(mode));
            }

            if (string.IsNullOrWhiteSpace(planHash) || string.IsNullOrWhiteSpace(recipeHash))
            {
                throw new ArgumentException("The report hashes must not be blank.");
            }

            if (summary == null || redirects == null || rejections == null || duplicateCandidates == null || reconciliation == null || summaryCsv == null)
            {
                throw new ArgumentNullException(nameof(summary), "The report parts must not be null.");
            }

            Mode = mode;
            PlanHash = planHash;
            RecipeHash = recipeHash;
            Summary = summary;
            Redirects = new List<ShopifyRedirect>(redirects).AsReadOnly();
            Rejections = new List<ShopifyStoreRejection>(rejections).AsReadOnly();
            DuplicateCandidates = new List<ShopifyStoreDuplicateCandidate>(duplicateCandidates).AsReadOnly();
            Reconciliation = reconciliation;
            SummaryCsv = summaryCsv;
        }

        /// <summary>Gets the bounded fuzzy duplicate review candidates.</summary>
        public IReadOnlyList<ShopifyStoreDuplicateCandidate> DuplicateCandidates { get; }

        /// <summary>Gets the run mode.</summary>
        public ShopifyStoreRecipeMode Mode { get; }

        /// <summary>Gets the SHA-256 plan hash binding recipe and input content.</summary>
        public string PlanHash { get; }

        /// <summary>Gets the recipe content hash.</summary>
        public string RecipeHash { get; }

        /// <summary>Gets the order total reconciliation.</summary>
        public ReconciliationResult Reconciliation { get; }

        /// <summary>Gets the full redirect list.</summary>
        public IReadOnlyList<ShopifyRedirect> Redirects { get; }

        /// <summary>Gets every rejected row with its reason.</summary>
        public IReadOnlyList<ShopifyStoreRejection> Rejections { get; }

        /// <summary>Gets the duplicate-review buckets too large to score.</summary>
        public IReadOnlyList<ShopifyStoreSkippedBucket> SkippedDuplicateBuckets { get; internal set; } = new List<ShopifyStoreSkippedBucket>().AsReadOnly();

        /// <summary>Gets the entity counts.</summary>
        public ShopifyStoreRunSummary Summary { get; }

        /// <summary>Gets the summary table rendered as RFC 4180 CSV.</summary>
        public string SummaryCsv { get; }
    }

    /// <summary>The files an apply run writes under its artifact directory.</summary>
    public sealed class ShopifyStoreArtifacts
    {
        /// <summary>Creates artifact paths.</summary>
        /// <param name="summaryCsv">The summary CSV path.</param>
        /// <param name="rejectionsCsv">The rejections CSV path.</param>
        /// <param name="redirectsCsv">The redirects CSV path.</param>
        /// <param name="importedOrdersCsv">The imported order history CSV path.</param>
        /// <param name="importedOrderItemsCsv">The imported order line items CSV path.</param>
        /// <param name="reconciliationCsv">The reconciliation CSV path.</param>
        /// <param name="duplicateReviewCsv">The duplicate review CSV path.</param>
        public ShopifyStoreArtifacts(
            string summaryCsv,
            string rejectionsCsv,
            string redirectsCsv,
            string importedOrdersCsv,
            string importedOrderItemsCsv,
            string reconciliationCsv,
            string duplicateReviewCsv)
        {
            if (string.IsNullOrWhiteSpace(summaryCsv) || string.IsNullOrWhiteSpace(rejectionsCsv) || string.IsNullOrWhiteSpace(redirectsCsv) || string.IsNullOrWhiteSpace(importedOrdersCsv) || string.IsNullOrWhiteSpace(importedOrderItemsCsv) || string.IsNullOrWhiteSpace(reconciliationCsv) || string.IsNullOrWhiteSpace(duplicateReviewCsv))
            {
                throw new ArgumentException("Every artifact path must not be blank.");
            }

            SummaryCsv = summaryCsv;
            RejectionsCsv = rejectionsCsv;
            RedirectsCsv = redirectsCsv;
            ImportedOrdersCsv = importedOrdersCsv;
            ImportedOrderItemsCsv = importedOrderItemsCsv;
            ReconciliationCsv = reconciliationCsv;
            DuplicateReviewCsv = duplicateReviewCsv;
        }

        /// <summary>Gets the duplicate review CSV path.</summary>
        public string DuplicateReviewCsv { get; }

        /// <summary>Gets the imported order line items CSV path.</summary>
        public string ImportedOrderItemsCsv { get; }

        /// <summary>Gets the imported order history CSV path.</summary>
        public string ImportedOrdersCsv { get; }

        /// <summary>Gets the reconciliation CSV path.</summary>
        public string ReconciliationCsv { get; }

        /// <summary>Gets the redirects CSV path.</summary>
        public string RedirectsCsv { get; }

        /// <summary>Gets the rejections CSV path.</summary>
        public string RejectionsCsv { get; }

        /// <summary>Gets the summary CSV path.</summary>
        public string SummaryCsv { get; }
    }

    /// <summary>The result of an approved apply run.</summary>
    public sealed class ShopifyStoreApplyResult
    {
        /// <summary>Creates an apply result.</summary>
        /// <param name="report">The apply report.</param>
        /// <param name="artifacts">The written artifact paths.</param>
        public ShopifyStoreApplyResult(ShopifyStoreRunReport report, ShopifyStoreArtifacts artifacts)
        {
            if (report == null)
            {
                throw new ArgumentNullException(nameof(report));
            }

            if (artifacts == null)
            {
                throw new ArgumentNullException(nameof(artifacts));
            }

            Report = report;
            Artifacts = artifacts;
        }

        /// <summary>Gets the written artifact paths.</summary>
        public ShopifyStoreArtifacts Artifacts { get; }

        /// <summary>Gets the apply report.</summary>
        public ShopifyStoreRunReport Report { get; }
    }

    /// <summary>The exact plan hash an operator approved before an apply run.</summary>
    public sealed class ShopifyStoreApproval
    {
        /// <summary>Creates an approval for one exact plan hash.</summary>
        /// <param name="approvedPlanHash">The plan hash the operator approved.</param>
        public ShopifyStoreApproval(string approvedPlanHash)
        {
            if (string.IsNullOrWhiteSpace(approvedPlanHash))
            {
                throw new ArgumentException("The approved plan hash must not be blank.", nameof(approvedPlanHash));
            }

            ApprovedPlanHash = approvedPlanHash;
        }

        /// <summary>Gets the plan hash the operator approved.</summary>
        public string ApprovedPlanHash { get; }
    }

    /// <summary>The five source CSV files a Shopify store migration recipe reads.</summary>
    public sealed class ShopifyStoreSourceFiles
    {
        /// <summary>Creates source file paths.</summary>
        /// <param name="products">The product export CSV path.</param>
        /// <param name="customers">The customer export CSV path.</param>
        /// <param name="orders">The order export CSV path.</param>
        /// <param name="orderItems">The order line item export CSV path.</param>
        /// <param name="collections">The collection export CSV path.</param>
        public ShopifyStoreSourceFiles(string products, string customers, string orders, string orderItems, string collections)
        {
            Products = RequirePath(products, nameof(products));
            Customers = RequirePath(customers, nameof(customers));
            Orders = RequirePath(orders, nameof(orders));
            OrderItems = RequirePath(orderItems, nameof(orderItems));
            Collections = RequirePath(collections, nameof(collections));
        }

        /// <summary>Gets the collection export CSV path.</summary>
        public string Collections { get; }

        /// <summary>Gets the customer export CSV path.</summary>
        public string Customers { get; }

        /// <summary>Gets the order line item export CSV path.</summary>
        public string OrderItems { get; }

        /// <summary>Gets the order export CSV path.</summary>
        public string Orders { get; }

        /// <summary>Gets the product export CSV path.</summary>
        public string Products { get; }

        private static string RequirePath(string path, string parameterName)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("The source file path must not be blank.", parameterName);
            }

            return path;
        }
    }

    /// <summary>The inputs of an approved apply run.</summary>
    public sealed class ShopifyStoreApplyRequest
    {
        /// <summary>Creates an apply request.</summary>
        /// <param name="recipe">The recipe that maps and validates the sources.</param>
        /// <param name="sources">The source CSV files.</param>
        /// <param name="target">The Shopify target adapter.</param>
        /// <param name="artifactDirectory">The directory the run writes its artifact files into.</param>
        /// <param name="approval">The exact approved plan hash.</param>
        /// <param name="checkpointStore">The checkpoint store used to resume interrupted runs.</param>
        public ShopifyStoreApplyRequest(
            ShopifyStoreRecipeSpec recipe,
            ShopifyStoreSourceFiles sources,
            IShopifyStoreTarget target,
            string artifactDirectory,
            ShopifyStoreApproval approval,
            IShopifyStoreCheckpointStore checkpointStore)
        {
            if (recipe == null)
            {
                throw new ArgumentNullException(nameof(recipe));
            }

            if (sources == null)
            {
                throw new ArgumentNullException(nameof(sources));
            }

            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            if (string.IsNullOrWhiteSpace(artifactDirectory))
            {
                throw new ArgumentException("The artifact directory must not be blank.", nameof(artifactDirectory));
            }

            if (approval == null)
            {
                throw new ArgumentNullException(nameof(approval));
            }

            if (checkpointStore == null)
            {
                throw new ArgumentNullException(nameof(checkpointStore));
            }

            Recipe = recipe;
            Sources = sources;
            Target = target;
            ArtifactDirectory = artifactDirectory;
            Approval = approval;
            CheckpointStore = checkpointStore;
        }

        /// <summary>Gets the exact approved plan hash.</summary>
        public ShopifyStoreApproval Approval { get; }

        /// <summary>Gets the artifact directory.</summary>
        public string ArtifactDirectory { get; }

        /// <summary>Gets the checkpoint store.</summary>
        public IShopifyStoreCheckpointStore CheckpointStore { get; }

        /// <summary>Gets the recipe.</summary>
        public ShopifyStoreRecipeSpec Recipe { get; }

        /// <summary>Gets the source CSV files.</summary>
        public ShopifyStoreSourceFiles Sources { get; }

        /// <summary>Gets the Shopify target adapter.</summary>
        public IShopifyStoreTarget Target { get; }
    }

    /// <summary>The base exception for recipe loading, validation and input errors.</summary>
    public class ShopifyStoreRecipeException : Exception
    {
        /// <summary>Creates an exception with a message.</summary>
        /// <param name="message">The error message.</param>
        public ShopifyStoreRecipeException(string message)
            : base(message)
        {
        }

        /// <summary>Creates an exception with a message and inner exception.</summary>
        /// <param name="message">The error message.</param>
        /// <param name="innerException">The cause.</param>
        public ShopifyStoreRecipeException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }

    /// <summary>Thrown when a recipe input file is missing, unreadable or does not match its column map.</summary>
    public sealed class ShopifyStoreRecipeInputException : ShopifyStoreRecipeException
    {
        /// <summary>Creates an input exception with a message.</summary>
        /// <param name="message">The error message.</param>
        public ShopifyStoreRecipeInputException(string message)
            : base(message)
        {
        }

        /// <summary>Creates an input exception with a message and inner exception.</summary>
        /// <param name="message">The error message.</param>
        /// <param name="innerException">The cause.</param>
        public ShopifyStoreRecipeInputException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }

    /// <summary>Thrown when an apply run is not approved for the exact current plan hash.</summary>
    public sealed class ShopifyStoreRecipeApprovalException : ShopifyStoreRecipeException
    {
        /// <summary>Creates an approval exception with a message.</summary>
        /// <param name="message">The error message.</param>
        public ShopifyStoreRecipeApprovalException(string message)
            : base(message)
        {
        }
    }
}
