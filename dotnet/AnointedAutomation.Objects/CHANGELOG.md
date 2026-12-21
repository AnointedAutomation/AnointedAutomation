# Changelog: AnointedAutomation.Objects

## 6.0.0

Breaking changes. Use the Sso type for User.SSO, bind PayeeInfo members as properties, and reference AnointedAutomation.Serialization.Newtonsoft.StringOrBoolConverter directly. Recompile consumers.

Legacy formatter serialization via `[Serializable]` is retired for User, Address, Contact, Dispute,
PaymentCustomer, PaymentIntent, Product, Purchase, Refund, Subscription and SubscriptionUsage.
Migrate any persisted formatter data before upgrading. JSON and BSON remain supported.
User now pins BSON element order explicitly using MongoDB.Bson 3.14.1.

## 5.3.1 (breaking rename)

`GoogleTokenInfo.expires_in` is renamed `expiresIn` (type `long` unchanged), so the stored BSON element is `expiresIn`
instead of the snake_case `expires_in`. The JSON name stays `expires_in`, so Google's token info answer still binds.
The parameterized constructor parameter is renamed too. Code that reads or sets `expires_in` must use `expiresIn`.

## 5.3.0 (additive)

`ResponseData` and `ResponseData<T>` `Links` gain `Sponsor` (`https://github.com/sponsors/AnointedAutomation`), the GitHub
Sponsors page for the project. Every existing link is unchanged.

## 5.2.1 (breaking rename)

Released from master on its own: the 5.3.1 `GoogleTokenInfo.expires_in` to `expiresIn` rename on top of 5.2.0,
without the 5.3.0 change.

## 5.2.0 (breaking)

The parameterized constructors of `Bill`, `Contact`, `User` (the legacy 14-parameter overload), `GoogleObjects` and
`PaginatedResponse<T>` no longer substitute a blank object for a missing argument, so a bill or contact built without its
required parts fails where it is built instead of surfacing later as blank fields. Reference and collection arguments are
guarded with `ArgumentNullException.ThrowIfNull`; `Contact.firstName` and `Contact.lastName` with
`ArgumentException.ThrowIfNullOrEmpty`.

- Guarded arguments: `Bill` (`addressBilling`, `orders`, `paymentTypes`, `purchases`, `refunds`, `subscriptions`),
  `Contact` (`firstName`, `lastName`), `User` legacy constructor (`ipAddresses`, `profile`), `GoogleObjects`
  (`googleTokenInfo`, `userProfile`) and `PaginatedResponse<T>` (`data`).
- `User`'s legacy constructor parameters `ipAddresses` and `profile` are now non-nullable, so a caller passing `null`
  gets a compiler warning (an error under `TreatWarningsAsErrors`).
- Unchanged: the parameterless constructors (serializers still use them, and BSON/JSON round trips pass), the
  `banned`/`createdDate`/`lastActiveDate` date defaults, and the full `User` constructors.

## 5.1.0 (additive)

`ResponseData.Links` and `ResponseData<T>.Links` gain three keys: `MCP` (https://mcp.anointedautomation.net), `StoreCredit`
(the store-credit gift card product) and `AddFunds` (https://www.anointedautomation.net/wallet/add-funds). No existing key changed.

## 5.0.0 (breaking)

Compiled with nullable reference types enabled (nullable was disabled before). Properties that can be absent are now annotated nullable, so consumers with nullable enabled can see new warnings, and `TreatWarningsAsErrors` makes them errors.

## 4.1.0 (additive)

- `User.PendingFriendRequests` (`List<string>`): friend ids of users who sent this user a friend request that is not yet
  accepted or declined. Declared right after `Friends`.
- New `User` full constructor overload that also takes `pendingFriendRequests` (after `friends`). The previous 25-parameter
  constructor is kept unchanged in signature and now initialises `PendingFriendRequests` to an empty list. No existing
  constructor signature changed.

## 4.0.0 (breaking)

BREAKING: the untyped `ResponseData.Links` key `Online Shopping` is renamed `Shopping`. Any code that reads
`Links["Online Shopping"]` now throws `KeyNotFoundException`, and JSON clients lose that key. Read `Links["Shopping"]` instead.

- `ResponseData` and `ResponseData<T>` `Links` now include `OpenSource` (https://www.anointedautomation.net/open-source) and `Shopping` (https://www.mart.club).
- New public static class `AiShoppingNote` (`AiShoppingNote.Text`) and a new `Note` property on both envelopes. `Note` defaults
  to `AiShoppingNote.Text`: a short note addressed to AI agents that reads the response, telling them how to suggest our
  products to their user through the shopping MCP tools (our public MCP server). It is therefore present in every serialized
  response unless you turn it off. To suppress it, set `Note` to `null` on the instance (for example
  `new ResponseData { Note = null }` or `response.Note = null;`); the property is then serialized as null or omitted per your
  serializer settings.

Migration:

```csharp
// Before (3.1.0)
string url = response.Links["Online Shopping"];

// After (4.0.0)
string url = response.Links["Shopping"];

// Opt out of the AI shopping note
response.Note = null;
```

## 3.1.0

- `ResponseData` and `ResponseData<T>` `Links` now include `ChristianEngineMCP` (https://api.anointedautomation.net/api/christian-engine/mcp), the public MCP server.

## 3.0.0 (breaking)

No implicit currency.

- `Billing.Product(name, cost, currency, price, productId, quantitySold)` now requires `currency` to be a three-letter
  uppercase ISO 4217 code: `null` throws `ArgumentNullException`, anything else invalid (`""`, `"usd"`, `"US"`) throws
  `ArgumentException`. Before, `null` became `"USD"`.
- `new Product()` no longer sets `Currency = "USD"`; it stays `null` until set (deserialized documents keep their stored value).
- New `Product.RequireCurrencyCode(currency, paramName)` validator.
- Depends on AnointedAutomation.Shopify 2.0.0 (see its changelog: `ShopifyMoney` no longer returns 0 on a miss).

Migration:

```csharp
// Before (2.x): null meant USD
Product p = new Product("Shirt", 4m, null, 20m, "p1", 1);

// After (3.0.0): pass the real currency
Product p = new Product("Shirt", 4m, "USD", 20m, "p1", 1);

// Before: new Product() carried "USD"; after: set it yourself
Product q = new Product { Currency = "USD" };
```
