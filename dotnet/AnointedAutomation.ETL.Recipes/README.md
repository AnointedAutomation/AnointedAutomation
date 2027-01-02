# AnointedAutomation.ETL.Recipes

Jesus is King ✝️

Editable, versioned ETL recipes that compose `AnointedAutomation.ETL`, `DataMapper`, `DataQuality`, `Matching`, `Reporting` and `Reconciliation`. Ships a Shopify store migration recipe that moves a store from another platform's exports into a real Shopify target through preview, dry-run and explicit-approval apply.

[![NuGet](https://img.shields.io/nuget/v/AnointedAutomation.ETL.Recipes.svg)](https://www.nuget.org/packages/AnointedAutomation.ETL.Recipes) [![Downloads](https://img.shields.io/nuget/dt/AnointedAutomation.ETL.Recipes.svg)](https://www.nuget.org/packages/AnointedAutomation.ETL.Recipes)

## Installation

```bash
dotnet add package AnointedAutomation.ETL.Recipes
```

- Target framework: `net10.0`
- Dependencies: `AnointedAutomation.ETL`, `DataMapper`, `DataQuality`, `Matching`, `Reporting`, `Reconciliation`, `Logging`

## What it does

- Reads source CSV exports by editable column maps (products, customers, orders, order items, collections); a new source platform is a new recipe JSON file.
- Validates and normalizes rows with per-row rejections (reason + detail), never silent drops.
- Builds products/variants (options, images), collections, customers, historical imported orders and URL redirects.
- Preview profiles inputs only. Dry-run maps and reports created/updated/unchanged/rejected with zero writes. Apply requires the exact approved plan hash.
- Apply is idempotent and resumable via `IShopifyStoreCheckpointStore` (a completed key is recorded only after a successful write). Reruns produce zero duplicate creates.
- Reports duplicates (Matching), reconciliation (Reconciliation) and a summary CSV (Reporting). No live orders, passwords or payment data are read or written.

## Supported source shapes and limits

Required logical fields (mapped by column name in the recipe):

- Products: `productId, title, oldPath, sku, price, inventoryQuantity` (optional: `compareAtPrice, barcode, option1Name/Value..option3Name/Value, imageUrl, imageAlt, seoTitle, seoDescription`)
- Customers: `customerId, email, marketingConsent` (optional: name/phone/address fields)
- Orders: `orderId, orderNumber, orderDate, customerId, currency, total` (optional: `status`)
- Order items: `orderId, sku, quantity, unitPrice` (optional: `title`)
- Collections: `collectionId, title, oldPath` (optional: `seoTitle, seoDescription`)

Limits (recipe `limits`, enforced per product):

- Max options per product: 1-3 (`maxOptionsPerProduct`, Shopify limit 3)
- Max values per option: 1-100 (`maxValuesPerOption`)
- Max variants per product: 1-100 (`maxVariantsPerProduct`, Shopify limit 100)

Other rules: old paths must start with `/`; image URLs must be absolute http/https image URLs; currencies are ISO 4217; marketing consent is carried only from explicit configured values; order/customer/product identity collisions and bad rows are rejected with a stable reason.

## Sample recipe

A versioned sample (recipe + synthetic inputs + expected summary) ships in `Recipes/shopify-store-migration/` and is packed with the package.

## Quick start

```csharp
using AnointedAutomation.ETL.Recipes;

ShopifyStoreRecipeSpec recipe = ShopifyStoreRecipeSpec.Load("Recipes/shopify-store-migration/recipe.json");
ShopifyStoreSourceFiles sources = new ShopifyStoreSourceFiles(
    "products.csv", "customers.csv", "orders.csv", "order_items.csv", "collections.csv");

ShopifyStoreProfile profile = ShopifyStoreMigrationRecipe.Preview(recipe, sources);
ShopifyStoreRunReport dryRun = await ShopifyStoreMigrationRecipe.DryRunAsync(recipe, sources, target);

string planHash = ShopifyStoreMigrationRecipe.ComputePlanHash(recipe, sources);
ShopifyStoreApplyResult applied = await ShopifyStoreMigrationRecipe.ApplyAsync(
    new ShopifyStoreApplyRequest(recipe, sources, target, "artifacts", new ShopifyStoreApproval(planHash), checkpointStore));
```

## License

MIT. See [LICENSE](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/LICENSE).
Copyright © Anointed Automation Corporation. Stewarded by Alexander Fields.
Jesus is King ✝️
