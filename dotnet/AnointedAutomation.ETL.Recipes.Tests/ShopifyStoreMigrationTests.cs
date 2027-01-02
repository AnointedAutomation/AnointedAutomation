// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.ETL.Recipes;
using Xunit;

namespace AnointedAutomation.ETL.Recipes.Tests
{
    public sealed class ShopifyStoreMigrationTests : IDisposable
    {
        private const string CollectionHeader = "collectionId,title,oldPath,handle";
        private const string CustomerHeader = "customerId,email,marketingConsent";
        private const string OrderHeader = "orderId,orderNumber,orderDate,customerId,currency,total";
        private const string OrderItemHeader = "orderId,sku,quantity,unitPrice";
        private const string ProductHeader = "productId,title,oldPath,sku,price,inventoryQuantity,option1Name,option1Value,option2Name,option2Value,option3Name,option3Value,imageUrl,imageAlt";

        private readonly string directory;

        public ShopifyStoreMigrationTests()
        {
            directory = Path.Combine(Path.GetTempPath(), "shopify-recipe-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
        }

        [Fact]
        public async Task Apply_MigratesFiveThousandProductsTenThousandCustomers_WithExactCountsRedirectsAndRerunIdempotence()
        {
            ShopifyStoreRecipeSpec recipe = CreateRecipe(
                ProductMap("productId", "title", "oldPath", "sku", "price", "inventoryQuantity", "option1Name", "option1Value"),
                CustomerMap("customerId", "email", "marketingConsent"),
                OrderMap("orderId", "orderNumber", "orderDate", "customerId", "currency", "total"),
                OrderItemMap("orderId", "sku", "quantity", "unitPrice"),
                CollectionMap("collectionId", "title", "oldPath"));

            List<string> productRows = new List<string>(10000);
            for (int index = 1; index <= 5000; index++)
            {
                string id = "p" + index.ToString(CultureInfo.InvariantCulture);
                string path = "/products/" + id;
                string title = "Product " + index.ToString(CultureInfo.InvariantCulture);
                productRows.Add(id + "," + title + "," + path + "," + id + "-s,10.00,1,Color,Red");
                productRows.Add(id + "," + title + "," + path + "," + id + "-m,12.00,2,Color,Blue");
            }
            WriteCsv(Path.Combine(directory, "products.csv"), ProductHeader, productRows);

            List<string> customerRows = new List<string>(10000);
            for (int index = 1; index <= 10000; index++)
            {
                string id = "c" + index.ToString(CultureInfo.InvariantCulture);
                customerRows.Add(id + ",user" + index.ToString(CultureInfo.InvariantCulture) + "@example.com,yes");
            }
            WriteCsv(Path.Combine(directory, "customers.csv"), CustomerHeader, customerRows);

            WriteCsv(Path.Combine(directory, "collections.csv"),
                CollectionHeader,
                new[] { "col1,Featured,/collections/featured,featured", "col2,Sale,/collections/sale,sale" });

            List<string> orderRows = new List<string>(10000);
            List<string> orderItemRows = new List<string>(10000);
            for (int index = 1; index <= 10000; index++)
            {
                string orderId = "o" + index.ToString(CultureInfo.InvariantCulture);
                string customerId = "c" + index.ToString(CultureInfo.InvariantCulture);
                string productIndex = ((index - 1) % 5000 + 1).ToString(CultureInfo.InvariantCulture);
                string sku = "p" + productIndex + "-s";
                orderRows.Add(orderId + "," + (1000 + index).ToString(CultureInfo.InvariantCulture) + ",2024-01-01," + customerId + ",USD,10.00");
                orderItemRows.Add(orderId + "," + sku + ",1,10.00");
            }
            WriteCsv(Path.Combine(directory, "orders.csv"), OrderHeader, orderRows);
            WriteCsv(Path.Combine(directory, "orderItems.csv"), OrderItemHeader, orderItemRows);

            ShopifyStoreSourceFiles sources = new ShopifyStoreSourceFiles(
                Path.Combine(directory, "products.csv"),
                Path.Combine(directory, "customers.csv"),
                Path.Combine(directory, "orders.csv"),
                Path.Combine(directory, "orderItems.csv"),
                Path.Combine(directory, "collections.csv"));

            InMemoryShopifyStoreTarget target = new InMemoryShopifyStoreTarget();
            InMemoryShopifyStoreCheckpointStore checkpoint = new InMemoryShopifyStoreCheckpointStore();
            string planHash = ShopifyStoreMigrationRecipe.ComputePlanHash(recipe, sources);
            ShopifyStoreApplyRequest request = new ShopifyStoreApplyRequest(
                recipe,
                sources,
                target,
                Path.Combine(directory, "artifacts"),
                new ShopifyStoreApproval(planHash),
                checkpoint);

            ShopifyStoreApplyResult result = await ShopifyStoreMigrationRecipe.ApplyAsync(request);

            Assert.Equal(10000, result.Report.Summary.Products.SourceRows);
            Assert.Equal(5000, result.Report.Summary.Products.Accepted);
            Assert.Equal(10000, result.Report.Summary.AcceptedVariants);
            Assert.Equal(10000, result.Report.Summary.Customers.SourceRows);
            Assert.Equal(10000, result.Report.Summary.Customers.Accepted);
            Assert.Equal(10000, result.Report.Summary.Orders.SourceRows);
            Assert.Equal(10000, result.Report.Summary.Orders.Accepted);
            Assert.Equal(10000, result.Report.Summary.OrderItems.Accepted);
            Assert.Equal(2, result.Report.Summary.Collections.Accepted);
            Assert.Equal(5002, result.Report.Summary.Redirects.Accepted);
            Assert.Empty(result.Report.Rejections);
            Assert.Equal(5000, target.Products.Count);
            Assert.Equal(10000, target.Customers.Count);
            Assert.Equal(10000, target.ImportedOrders.Count);
            Assert.Equal(5002, target.Redirects.Count);
            Assert.Equal(5002, result.Report.Redirects.Count);
            Assert.All(target.Products, product => Assert.Equal(2, product.Variants.Count));

            ShopifyStoreApplyResult rerun = await ShopifyStoreMigrationRecipe.ApplyAsync(request);
            Assert.Equal(0, rerun.Report.Summary.Products.Created);
            Assert.Equal(0, rerun.Report.Summary.Customers.Created);
            Assert.Equal(0, rerun.Report.Summary.Orders.Created);
            Assert.Equal(0, rerun.Report.Summary.Collections.Created);
            Assert.Equal(0, rerun.Report.Summary.Redirects.Created);
            Assert.Equal(5000, rerun.Report.Summary.Products.Resumed);
            Assert.Equal(10000, rerun.Report.Summary.Customers.Resumed);
            Assert.Equal(10000, rerun.Report.Summary.Orders.Resumed);
            Assert.Equal(5002, rerun.Report.Summary.Redirects.Resumed);
            Assert.Equal(0, rerun.Report.Summary.OrderItems.Created);
            Assert.Equal(10000, rerun.Report.Summary.OrderItems.Resumed);
            Assert.Equal(5000, target.Products.Count);
            Assert.Equal(10000, target.Customers.Count);
            Assert.Equal(10000, target.ImportedOrders.Count);
            Assert.Equal(5002, target.Redirects.Count);
        }

        [Fact]
        public async Task Apply_MigratesSyntheticStoreWithExactCountsAndRedirects()
        {
            ShopifyStoreRecipeSpec recipe = CreateRecipe(
                ProductMap("productId", "title", "oldPath", "sku", "price", "inventoryQuantity", "option1Name", "option1Value"),
                CustomerMap("customerId", "email", "marketingConsent"),
                OrderMap("orderId", "orderNumber", "orderDate", "customerId", "currency", "total"),
                OrderItemMap("orderId", "sku", "quantity", "unitPrice"),
                CollectionMap("collectionId", "title", "oldPath"));

            ShopifyStoreSourceFiles sources = WriteStore(
                products: new[]
                {
                    "p1,Widget,/products/widget,sku1,10.00,5,Color,Red",
                    "p1,Widget,/products/widget,sku2,12.00,3,Color,Blue"
                },
                customers: new[] { "c1,buyer@example.com,yes" },
                orders: new[] { "o1,1001,2024-01-01,c1,USD,22.00" },
                orderItems: new[] { "o1,sku1,1,10.00", "o1,sku2,1,12.00" },
                collections: new[] { "col1,Featured,/collections/featured,featured" });

            InMemoryShopifyStoreTarget target = new InMemoryShopifyStoreTarget();
            InMemoryShopifyStoreCheckpointStore checkpoint = new InMemoryShopifyStoreCheckpointStore();
            string planHash = ShopifyStoreMigrationRecipe.ComputePlanHash(recipe, sources);
            ShopifyStoreApplyResult result = await ShopifyStoreMigrationRecipe.ApplyAsync(new ShopifyStoreApplyRequest(
                recipe,
                sources,
                target,
                Path.Combine(directory, "artifacts"),
                new ShopifyStoreApproval(planHash),
                checkpoint));

            Assert.Equal(2, result.Report.Summary.Products.SourceRows);
            Assert.Equal(1, result.Report.Summary.Products.Accepted);
            Assert.Equal(2, result.Report.Summary.AcceptedVariants);
            Assert.Equal(1, result.Report.Summary.Collections.Accepted);
            Assert.Equal(1, result.Report.Summary.Customers.Accepted);
            Assert.Equal(1, result.Report.Summary.Orders.Accepted);
            Assert.Equal(2, result.Report.Summary.OrderItems.Accepted);
            Assert.Equal(2, target.Products[0].Variants.Count);
            Assert.Single(target.Products);
            Assert.Single(target.Collections);
            Assert.Single(target.Customers);
            Assert.Single(target.ImportedOrders);
            Assert.Equal(2, target.Redirects.Count);

            ShopifyStoreApplyResult rerun = await ShopifyStoreMigrationRecipe.ApplyAsync(new ShopifyStoreApplyRequest(
                recipe,
                sources,
                target,
                Path.Combine(directory, "artifacts"),
                new ShopifyStoreApproval(planHash),
                checkpoint));
            Assert.Equal(0, rerun.Report.Summary.Products.Created);
            Assert.Equal(0, rerun.Report.Summary.Collections.Created);
            Assert.Equal(0, rerun.Report.Summary.Customers.Created);
            Assert.Equal(0, rerun.Report.Summary.Orders.Created);
            Assert.Equal(0, rerun.Report.Summary.Redirects.Created);
            Assert.Equal(1, rerun.Report.Summary.Products.Resumed);
            Assert.Equal(1, rerun.Report.Summary.Collections.Resumed);
            Assert.Equal(1, rerun.Report.Summary.Customers.Resumed);
            Assert.Equal(1, rerun.Report.Summary.Orders.Resumed);
            Assert.Equal(2, rerun.Report.Summary.Redirects.Resumed);
            Assert.Equal(0, rerun.Report.Summary.OrderItems.Created);
            Assert.Equal(2, rerun.Report.Summary.OrderItems.Resumed);
        }

        [Fact]
        public async Task Apply_ResumesAfterTargetInterruptionWithoutLosingCompletedWrites()
        {
            ShopifyStoreRecipeSpec recipe = CreateRecipe(
                ProductMap("productId", "title", "oldPath", "sku", "price", "inventoryQuantity", "option1Name", "option1Value"),
                CustomerMap("customerId", "email", "marketingConsent"),
                OrderMap("orderId", "orderNumber", "orderDate", "customerId", "currency", "total"),
                OrderItemMap("orderId", "sku", "quantity", "unitPrice"),
                CollectionMap("collectionId", "title", "oldPath"));

            ShopifyStoreSourceFiles sources = WriteStore(
                products: new[]
                {
                    "p1,Widget,/products/widget,sku1,10.00,5,Color,Red",
                    "p1,Widget,/products/widget,sku2,12.00,3,Color,Blue",
                    "p2,Gadget,/products/gadget,sku3,7.00,2,Color,Green"
                },
                customers: new[]
                {
                    "c1,buyer@example.com,yes",
                    "c2,other@example.com,no"
                },
                orders: new[]
                {
                    "o1,1001,2024-01-01,c1,USD,10.00",
                    "o2,1002,2024-01-02,c2,USD,12.00"
                },
                orderItems: new[]
                {
                    "o1,sku1,1,10.00",
                    "o2,sku3,2,6.00"
                },
                collections: new[] { "col1,Featured,/collections/featured,featured" });

            InterruptibleTarget firstRun = new InterruptibleTarget(failAfter: 3);
            InMemoryShopifyStoreCheckpointStore checkpoint = new InMemoryShopifyStoreCheckpointStore();
            string planHash = ShopifyStoreMigrationRecipe.ComputePlanHash(recipe, sources);
            ShopifyStoreApplyRequest request = new ShopifyStoreApplyRequest(
                recipe,
                sources,
                firstRun,
                Path.Combine(directory, "artifacts"),
                new ShopifyStoreApproval(planHash),
                checkpoint);

            await Assert.ThrowsAsync<InvalidOperationException>(() => ShopifyStoreMigrationRecipe.ApplyAsync(request));

            Assert.Equal(3, firstRun.SuccessfulWrites);
            IReadOnlySet<string> keys = await checkpoint.LoadCompletedKeysAsync(planHash, default);
            Assert.Single(keys);

            InterruptibleTarget secondRun = new InterruptibleTarget(failAfter: int.MaxValue);
            ShopifyStoreApplyResult result = await ShopifyStoreMigrationRecipe.ApplyAsync(new ShopifyStoreApplyRequest(
                recipe,
                sources,
                secondRun,
                Path.Combine(directory, "artifacts2"),
                new ShopifyStoreApproval(planHash),
                checkpoint));

            Assert.Equal(2, result.Report.Summary.Products.Resumed);
            Assert.Equal(1, result.Report.Summary.Products.Created);
            Assert.Equal(0, result.Report.Summary.Customers.Resumed);
            Assert.Equal(2, result.Report.Summary.Customers.Created);
            Assert.Equal(0, result.Report.Summary.Orders.Resumed);
            Assert.Equal(2, result.Report.Summary.Orders.Created);
            Assert.Equal(0, result.Report.Summary.OrderItems.Created);
            Assert.Equal(0, result.Report.Summary.OrderItems.Resumed);
            Assert.Equal(3, result.Report.Summary.OrderItems.Created);
            Assert.Equal(8, secondRun.SuccessfulWrites);
            Assert.Equal(3, secondRun.Target.Products.Count);
            Assert.Equal(2, secondRun.Target.Customers.Count);
            Assert.Equal(2, secondRun.Target.ImportedOrders.Count);
            Assert.Equal(3, secondRun.Target.Products.Sum(product => product.Variants.Count));
        }

        [Fact]
        public async Task Apply_DoesNotWriteOrderItemsOnRerunAndDerivesTheirOutcomeFromTheOrder()
        {
            ShopifyStoreRecipeSpec recipe = CreateRecipe(
                ProductMap("productId", "title", "oldPath", "sku", "price", "inventoryQuantity", "option1Name", "option1Value"),
                CustomerMap("customerId", "email", "marketingConsent"),
                OrderMap("orderId", "orderNumber", "orderDate", "customerId", "currency", "total"),
                OrderItemMap("orderId", "sku", "quantity", "unitPrice"),
                CollectionMap("collectionId", "title", "oldPath"));

            ShopifyStoreSourceFiles sources = WriteStore(
                products: new[] { "p1,Widget,/products/widget,sku1,10.00,5,Color,Red" },
                customers: new[] { "c1,buyer@example.com,yes" },
                orders: new[] { "o1,1001,2024-01-01,c1,USD,10.00" },
                orderItems: new[] { "o1,sku1,1,10.00" },
                collections: new[] { "col1,Featured,/collections/featured,featured" });

            InMemoryShopifyStoreTarget target = new InMemoryShopifyStoreTarget();
            InMemoryShopifyStoreCheckpointStore checkpoint = new InMemoryShopifyStoreCheckpointStore();
            string planHash = ShopifyStoreMigrationRecipe.ComputePlanHash(recipe, sources);
            ShopifyStoreApplyResult first = await ShopifyStoreMigrationRecipe.ApplyAsync(new ShopifyStoreApplyRequest(
                recipe,
                sources,
                target,
                Path.Combine(directory, "artifacts"),
                new ShopifyStoreApproval(planHash),
                checkpoint));
            Assert.Equal(1, first.Report.Summary.Orders.Created);
            Assert.Equal(1, first.Report.Summary.OrderItems.Created);

            ShopifyStoreApplyResult rerun = await ShopifyStoreMigrationRecipe.ApplyAsync(new ShopifyStoreApplyRequest(
                recipe,
                sources,
                target,
                Path.Combine(directory, "artifacts2"),
                new ShopifyStoreApproval(planHash),
                checkpoint));
            Assert.Equal(1, rerun.Report.Summary.Orders.Resumed);
            Assert.Equal(0, rerun.Report.Summary.Orders.Created);
            Assert.Equal(1, rerun.Report.Summary.OrderItems.Resumed);
            Assert.Equal(0, rerun.Report.Summary.OrderItems.Created);
        }

        [Fact]
        public async Task Apply_IgnoresUnmappedSeoColumnsAndMapsOrderStatusOnlyWhenRequested()
        {
            ShopifyStoreRecipeSpec recipe = CreateRecipe(
                ProductMap("productId", "title", "oldPath", "sku", "price", "inventoryQuantity"),
                CustomerMap("customerId", "email", "marketingConsent"),
                OrderMap("orderId", "orderNumber", "orderDate", "customerId", "currency", "total"),
                OrderItemMap("orderId", "sku", "quantity", "unitPrice"),
                CollectionMap("collectionId", "title", "oldPath"));

            WriteCsv(Path.Combine(directory, "products.csv"),
                "productId,title,oldPath,sku,price,inventoryQuantity,seoTitle,seoDescription",
                new[] { "p1,Widget,/products/widget,sku1,10.00,5,SEO title,SEO description" });
            WriteCsv(Path.Combine(directory, "customers.csv"), CustomerHeader, new[] { "c1,buyer@example.com,yes" });
            WriteCsv(Path.Combine(directory, "collections.csv"), CollectionHeader, new[] { "col1,Featured,/collections/featured,featured" });
            WriteCsv(Path.Combine(directory, "orders.csv"), OrderHeader, new[] { "o1,1001,2024-01-01,c1,USD,10.00" });
            WriteCsv(Path.Combine(directory, "orderItems.csv"), OrderItemHeader, new[] { "o1,sku1,1,10.00" });

            ShopifyStoreSourceFiles sources = new ShopifyStoreSourceFiles(
                Path.Combine(directory, "products.csv"),
                Path.Combine(directory, "customers.csv"),
                Path.Combine(directory, "orders.csv"),
                Path.Combine(directory, "orderItems.csv"),
                Path.Combine(directory, "collections.csv"));

            ShopifyStoreRunReport report = await ShopifyStoreMigrationRecipe.DryRunAsync(recipe, sources, new InMemoryShopifyStoreTarget());
            Assert.Empty(report.Rejections);
            Assert.Equal(1, report.Summary.Products.Accepted);
        }

        [Fact]
        public async Task DryRun_RejectsDecimalCommaPriceWithInvalidPriceReason()
        {
            ShopifyStoreRecipeSpec recipe = CreateRecipe(
                ProductMap("productId", "title", "oldPath", "sku", "price", "inventoryQuantity"),
                CustomerMap("customerId", "email", "marketingConsent"),
                OrderMap("orderId", "orderNumber", "orderDate", "customerId", "currency", "total"),
                OrderItemMap("orderId", "sku", "quantity", "unitPrice"),
                CollectionMap("collectionId", "title", "oldPath"));

            ShopifyStoreSourceFiles sources = WriteStore(
                products: new[] { "p1,Widget,/products/widget,sku1,12,50,5" },
                customers: new[] { "c1,buyer@example.com,yes" },
                orders: new[] { "o1,1001,2024-01-01,c1,USD,12,50" },
                orderItems: new[] { "o1,sku1,1,12,50" },
                collections: new[] { "col1,Featured,/collections/featured,featured" });

            ShopifyStoreRunReport report = await ShopifyStoreMigrationRecipe.DryRunAsync(recipe, sources, new InMemoryShopifyStoreTarget());

            Assert.Contains(report.Rejections, rejection =>
                string.Equals(rejection.Reason, ShopifyStoreRejectionReasons.InvalidPrice, StringComparison.Ordinal));
            Assert.Equal(0, report.Summary.Products.Accepted);
            Assert.Equal(0, report.Summary.Orders.Accepted);
            Assert.Equal(0, report.Summary.OrderItems.Accepted);
        }

        [Fact]
        public async Task Apply_UsesSourceOrderTotalAndReconcilesLineSumSeparately()
        {
            ShopifyStoreRecipeSpec recipe = CreateRecipe(
                ProductMap("productId", "title", "oldPath", "sku", "price", "inventoryQuantity", "option1Name", "option1Value"),
                CustomerMap("customerId", "email", "marketingConsent"),
                OrderMap("orderId", "orderNumber", "orderDate", "customerId", "currency", "total"),
                OrderItemMap("orderId", "sku", "quantity", "unitPrice"),
                CollectionMap("collectionId", "title", "oldPath"));

            ShopifyStoreSourceFiles sources = WriteStore(
                products: new[]
                {
                    "p1,Widget,/products/widget,sku1,10.00,5,Color,Red",
                    "p2,Gadget,/products/gadget,sku2,12.00,3,Color,Blue"
                },
                customers: new[] { "c1,buyer@example.com,yes" },
                orders: new[] { "o1,1001,2024-01-01,c1,USD,25.00" },
                orderItems: new[] { "o1,sku1,1,10.00", "o1,sku2,1,12.00" },
                collections: new[] { "col1,Featured,/collections/featured,featured" });

            InMemoryShopifyStoreTarget target = new InMemoryShopifyStoreTarget();
            InMemoryShopifyStoreCheckpointStore checkpoint = new InMemoryShopifyStoreCheckpointStore();
            string planHash = ShopifyStoreMigrationRecipe.ComputePlanHash(recipe, sources);
            ShopifyStoreApplyResult result = await ShopifyStoreMigrationRecipe.ApplyAsync(new ShopifyStoreApplyRequest(
                recipe,
                sources,
                target,
                Path.Combine(directory, "artifacts"),
                new ShopifyStoreApproval(planHash),
                checkpoint));

            ShopifyImportedOrder order = Assert.Single(target.ImportedOrders);
            Assert.Equal(25.00m, order.Total);
            Assert.Equal(22.00m, order.LineItemsTotal);
            Assert.Single(result.Report.Reconciliation.Conflicts);
        }

        [Fact]
        public async Task Apply_AcceptsBlankConsentAsNoConsentAndKeepsTheOrder()
        {
            ShopifyStoreRecipeSpec recipe = CreateRecipe(
                ProductMap("productId", "title", "oldPath", "sku", "price", "inventoryQuantity", "option1Name", "option1Value"),
                CustomerMap("customerId", "email", "marketingConsent"),
                OrderMap("orderId", "orderNumber", "orderDate", "customerId", "currency", "total"),
                OrderItemMap("orderId", "sku", "quantity", "unitPrice"),
                CollectionMap("collectionId", "title", "oldPath"));

            ShopifyStoreSourceFiles sources = WriteStore(
                products: new[] { "p1,Widget,/products/widget,sku1,10.00,5,Color,Red" },
                customers: new[] { "c1,buyer@example.com," },
                orders: new[] { "o1,1001,2024-01-01,c1,USD,10.00" },
                orderItems: new[] { "o1,sku1,1,10.00" },
                collections: new[] { "col1,Featured,/collections/featured,featured" });

            InMemoryShopifyStoreTarget target = new InMemoryShopifyStoreTarget();
            InMemoryShopifyStoreCheckpointStore checkpoint = new InMemoryShopifyStoreCheckpointStore();
            string planHash = ShopifyStoreMigrationRecipe.ComputePlanHash(recipe, sources);
            ShopifyStoreApplyResult result = await ShopifyStoreMigrationRecipe.ApplyAsync(new ShopifyStoreApplyRequest(
                recipe,
                sources,
                target,
                Path.Combine(directory, "artifacts"),
                new ShopifyStoreApproval(planHash),
                checkpoint));

            Assert.Empty(result.Report.Rejections);
            Assert.Equal(1, result.Report.Summary.Customers.Accepted);
            Assert.False(target.Customers[0].MarketingConsent);
            Assert.Equal(1, target.ImportedOrders.Count);
        }

        [Fact]
        public async Task Apply_RejectsRepeatedVariantOptionCombinations()
        {
            ShopifyStoreRecipeSpec recipe = CreateRecipe(
                ProductMap("productId", "title", "oldPath", "sku", "price", "inventoryQuantity", "option1Name", "option1Value"),
                CustomerMap("customerId", "email", "marketingConsent"),
                OrderMap("orderId", "orderNumber", "orderDate", "customerId", "currency", "total"),
                OrderItemMap("orderId", "sku", "quantity", "unitPrice"),
                CollectionMap("collectionId", "title", "oldPath"));

            ShopifyStoreSourceFiles sources = WriteStore(
                products: new[]
                {
                    "p1,Widget,/products/widget,sku1,10.00,5,Color,Red",
                    "p1,Widget,/products/widget,sku2,12.00,3,Color,Red"
                },
                customers: new[] { "c1,buyer@example.com,yes" },
                orders: new[] { "o1,1001,2024-01-01,c1,USD,10.00" },
                orderItems: new[] { "o1,sku1,1,10.00" },
                collections: new[] { "col1,Featured,/collections/featured,featured" });

            ShopifyStoreRunReport report = await ShopifyStoreMigrationRecipe.DryRunAsync(recipe, sources, new InMemoryShopifyStoreTarget());
            Assert.Contains(report.Rejections, rejection =>
                string.Equals(rejection.Reason, ShopifyStoreRejectionReasons.DuplicateVariantCombination, StringComparison.Ordinal));
            Assert.Equal(0, report.Summary.Products.Accepted);
        }

        [Fact]
        public async Task Apply_SkipsRedirectsThatPointToTheTargetPathItself()
        {
            ShopifyStoreRecipeSpec recipe = CreateRecipe(
                ProductMap("productId", "title", "oldPath", "sku", "price", "inventoryQuantity"),
                CustomerMap("customerId", "email", "marketingConsent"),
                OrderMap("orderId", "orderNumber", "orderDate", "customerId", "currency", "total"),
                OrderItemMap("orderId", "sku", "quantity", "unitPrice"),
                CollectionMap("collectionId", "title", "oldPath"));

            ShopifyStoreSourceFiles sources = WriteStore(
                products: new[] { "p1,Widget,/products/widget,sku1,10.00,5" },
                customers: new[] { "c1,buyer@example.com,yes" },
                orders: new[] { "o1,1001,2024-01-01,c1,USD,10.00" },
                orderItems: new[] { "o1,sku1,1,10.00" },
                collections: new[] { "col1,Featured,/collections/featured,featured" });

            ShopifyStoreRunReport report = await ShopifyStoreMigrationRecipe.DryRunAsync(recipe, sources, new InMemoryShopifyStoreTarget());
            Assert.Empty(report.Redirects);
            Assert.Equal(0, report.Summary.Redirects.Rejected);
            Assert.Equal(0, report.Summary.Redirects.Accepted);
        }

        [Fact]
        public async Task Checkpoint_TornFinalLineIsTruncatedAndRoundTrips()
        {
            string path = Path.Combine(directory, "checkpoint.json");
            FileShopifyStoreCheckpointStore store = new FileShopifyStoreCheckpointStore(path);
            string planHash = ShopifyStoreMigrationRecipe.ComputePlanHash(
                CreateRecipe(
                    ProductMap("productId", "title", "oldPath", "sku", "price", "inventoryQuantity"),
                    CustomerMap("customerId", "email", "marketingConsent"),
                    OrderMap("orderId", "orderNumber", "orderDate", "customerId", "currency", "total"),
                    OrderItemMap("orderId", "sku", "quantity", "unitPrice"),
                    CollectionMap("collectionId", "title", "oldPath")),
                WriteStore(
                    products: new[] { "p1,Widget,/products/widget,sku1,10.00,5" },
                    customers: new[] { "c1,buyer@example.com,yes" },
                    orders: new[] { "o1,1001,2024-01-01,c1,USD,10.00" },
                    orderItems: new[] { "o1,sku1,1,10.00" },
                    collections: new[] { "col1,Featured,/collections/featured,featured" }));

            await store.AppendCompletedKeyAsync(planHash, "in-memory:product:p1", default);
            string original = await File.ReadAllTextAsync(path);
            Assert.EndsWith("\n", original);
            await File.WriteAllTextAsync(path, original + "{\"planHash\":\"broken\"");

            IReadOnlySet<string> keys = await store.LoadCompletedKeysAsync(planHash, default);
            Assert.Single(keys);
            Assert.Contains("in-memory:product:p1", keys);
            string after = await File.ReadAllTextAsync(path);
            Assert.EndsWith("\n", after);
            Assert.DoesNotContain("broken", after);
        }

        [Fact]
        public async Task CheckpointKeysAreBoundToTheTargetIdentity()
        {
            ShopifyStoreRecipeSpec recipe = CreateRecipe(
                ProductMap("productId", "title", "oldPath", "sku", "price", "inventoryQuantity", "option1Name", "option1Value"),
                CustomerMap("customerId", "email", "marketingConsent"),
                OrderMap("orderId", "orderNumber", "orderDate", "customerId", "currency", "total"),
                OrderItemMap("orderId", "sku", "quantity", "unitPrice"),
                CollectionMap("collectionId", "title", "oldPath"));

            ShopifyStoreSourceFiles sources = WriteStore(
                products: new[]
                {
                    "p1,Widget,/products/widget,sku1,10.00,5,Color,Red",
                    "p2,Gadget,/products/gadget,sku2,7.00,2,Color,Green"
                },
                customers: new[] { "c1,buyer@example.com,yes" },
                orders: new[] { "o1,1001,2024-01-01,c1,USD,10.00" },
                orderItems: new[] { "o1,sku1,1,10.00" },
                collections: new[] { "col1,Featured,/collections/featured,featured" });

            InMemoryShopifyStoreTarget first = new InMemoryShopifyStoreTarget("first");
            InMemoryShopifyStoreTarget second = new InMemoryShopifyStoreTarget("second");
            InMemoryShopifyStoreCheckpointStore checkpoint = new InMemoryShopifyStoreCheckpointStore();
            string planHash = ShopifyStoreMigrationRecipe.ComputePlanHash(recipe, sources);

            ShopifyStoreApplyResult firstResult = await ShopifyStoreMigrationRecipe.ApplyAsync(new ShopifyStoreApplyRequest(
                recipe,
                sources,
                first,
                Path.Combine(directory, "artifacts-first"),
                new ShopifyStoreApproval(planHash),
                checkpoint));
            Assert.Equal(2, firstResult.Report.Summary.Products.Created);

            ShopifyStoreApplyResult secondResult = await ShopifyStoreMigrationRecipe.ApplyAsync(new ShopifyStoreApplyRequest(
                recipe,
                sources,
                second,
                Path.Combine(directory, "artifacts-second"),
                new ShopifyStoreApproval(planHash),
                checkpoint));

            Assert.Equal(2, secondResult.Report.Summary.Products.Created);
            Assert.Equal(0, secondResult.Report.Summary.Products.Resumed);
            Assert.Equal(2, second.Products.Count);
        }

        [Fact]
        public async Task Apply_ShippedRecipeAndSampleDataMatchesExpectedSummary()
        {
            string sampleDirectory = Path.Combine(AppContext.BaseDirectory, "shopify-store-migration");
            ShopifyStoreRecipeSpec recipe = ShopifyStoreRecipeSpec.Load(Path.Combine(sampleDirectory, "recipe.json"));
            ShopifyStoreSourceFiles sources = new ShopifyStoreSourceFiles(
                Path.Combine(sampleDirectory, "products.csv"),
                Path.Combine(sampleDirectory, "customers.csv"),
                Path.Combine(sampleDirectory, "orders.csv"),
                Path.Combine(sampleDirectory, "orderItems.csv"),
                Path.Combine(sampleDirectory, "collections.csv"));

            ShopifyStoreApplyResult result = await ShopifyStoreMigrationRecipe.ApplyAsync(new ShopifyStoreApplyRequest(
                recipe,
                sources,
                new InMemoryShopifyStoreTarget(),
                Path.Combine(directory, "shipped-artifacts"),
                new ShopifyStoreApproval(ShopifyStoreMigrationRecipe.ComputePlanHash(recipe, sources)),
                new InMemoryShopifyStoreCheckpointStore()));

            string expected = await File.ReadAllTextAsync(Path.Combine(sampleDirectory, "expected-summary.csv"));
            Assert.Equal(expected, result.Report.SummaryCsv);
        }

        public void Dispose()
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }

        [Fact]
        public async Task DryRun_RejectsBadImagePerRowWithReason()
        {
            Dictionary<string, string> productMap = ProductMap(
                "productId", "title", "oldPath", "sku", "price", "inventoryQuantity", "imageUrl");
            ShopifyStoreRecipeSpec recipe = CreateRecipe(
                productMap,
                CustomerMap("customerId", "email", "marketingConsent"),
                OrderMap("orderId", "orderNumber", "orderDate", "customerId", "currency", "total"),
                OrderItemMap("orderId", "sku", "quantity", "unitPrice"),
                CollectionMap("collectionId", "title", "oldPath"));

            WriteCsv(Path.Combine(directory, "products.csv"),
                "productId,title,oldPath,sku,price,inventoryQuantity,imageUrl",
                new[] { "p1,Widget,/products/widget,sku1,10.00,5,ftp://bad/image.jpg" });
            WriteCsv(Path.Combine(directory, "customers.csv"), CustomerHeader, new[] { "c1,buyer@example.com,yes" });
            WriteCsv(Path.Combine(directory, "collections.csv"), CollectionHeader, new[] { "col1,Featured,/collections/featured,featured" });
            WriteCsv(Path.Combine(directory, "orders.csv"), OrderHeader, new[] { "o1,1001,2024-01-01,c1,USD,10.00" });
            WriteCsv(Path.Combine(directory, "orderItems.csv"), OrderItemHeader, new[] { "o1,sku1,1,10.00" });

            ShopifyStoreSourceFiles sources = new ShopifyStoreSourceFiles(
                Path.Combine(directory, "products.csv"),
                Path.Combine(directory, "customers.csv"),
                Path.Combine(directory, "orders.csv"),
                Path.Combine(directory, "orderItems.csv"),
                Path.Combine(directory, "collections.csv"));

            ShopifyStoreRunReport report = await ShopifyStoreMigrationRecipe.DryRunAsync(
                recipe,
                sources,
                new InMemoryShopifyStoreTarget());

            Assert.Contains(report.Rejections, rejection =>
                string.Equals(rejection.Reason, ShopifyStoreRejectionReasons.InvalidImage, StringComparison.Ordinal));
        }

        [Fact]
        public async Task DryRun_RejectsDuplicateSkuPerRowWithReason()
        {
            ShopifyStoreRecipeSpec recipe = CreateRecipe(
                ProductMap("productId", "title", "oldPath", "sku", "price", "inventoryQuantity"),
                CustomerMap("customerId", "email", "marketingConsent"),
                OrderMap("orderId", "orderNumber", "orderDate", "customerId", "currency", "total"),
                OrderItemMap("orderId", "sku", "quantity", "unitPrice"),
                CollectionMap("collectionId", "title", "oldPath"));

            ShopifyStoreSourceFiles sources = WriteStore(
                products: new[]
                {
                    "p1,Widget,/products/widget,sku1,10.00,5",
                    "p2,Other,/products/other,sku1,10.00,5"
                },
                customers: new[] { "c1,buyer@example.com,yes" },
                orders: new[] { "o1,1001,2024-01-01,c1,USD,10.00" },
                orderItems: new[] { "o1,sku1,1,10.00" },
                collections: new[] { "col1,Featured,/collections/featured,featured" });

            ShopifyStoreRunReport report = await ShopifyStoreMigrationRecipe.DryRunAsync(recipe, sources, new InMemoryShopifyStoreTarget());

            Assert.Contains(report.Rejections, rejection =>
                string.Equals(rejection.Reason, ShopifyStoreRejectionReasons.DuplicateSku, StringComparison.Ordinal));
            Assert.Equal(1, report.Summary.Products.Accepted);
            Assert.Equal(1, report.Summary.Products.Rejected);
        }

        [Fact]
        public async Task DryRun_RejectsOptionLimitPerRowWithReason()
        {
            Dictionary<string, string> productMap = ProductMap(
                "productId", "title", "oldPath", "sku", "price", "inventoryQuantity",
                "option1Name", "option1Value", "option2Name", "option2Value",
                "option3Name", "option3Value", "option4Name", "option4Value");
            ShopifyStoreRecipeSpec recipe = CreateRecipe(
                productMap,
                CustomerMap("customerId", "email", "marketingConsent"),
                OrderMap("orderId", "orderNumber", "orderDate", "customerId", "currency", "total"),
                OrderItemMap("orderId", "sku", "quantity", "unitPrice"),
                CollectionMap("collectionId", "title", "oldPath"));

            ShopifyStoreSourceFiles sources = WriteStore(
                products: new[] { "p1,Widget,/products/widget,sku1,10.00,5,Color,Red,Size,S,Shape,Square,Material,Cotton" },
                customers: new[] { "c1,buyer@example.com,yes" },
                orders: new[] { "o1,1001,2024-01-01,c1,USD,10.00" },
                orderItems: new[] { "o1,sku1,1,10.00" },
                collections: new[] { "col1,Featured,/collections/featured,featured" });

            ShopifyStoreRunReport report = await ShopifyStoreMigrationRecipe.DryRunAsync(recipe, sources, new InMemoryShopifyStoreTarget());

            Assert.Contains(report.Rejections, rejection =>
                string.Equals(rejection.Reason, ShopifyStoreRejectionReasons.OptionLimit, StringComparison.Ordinal));
        }

        [Fact]
        public async Task DryRun_RejectsVariantLimitPerRowWithReason()
        {
            ShopifyStoreRecipeSpec recipe = CreateRecipe(
                ProductMap("productId", "title", "oldPath", "sku", "price", "inventoryQuantity", "option1Name", "option1Value"),
                CustomerMap("customerId", "email", "marketingConsent"),
                OrderMap("orderId", "orderNumber", "orderDate", "customerId", "currency", "total"),
                OrderItemMap("orderId", "sku", "quantity", "unitPrice"),
                CollectionMap("collectionId", "title", "oldPath"));
            recipe.Limits.MaxVariantsPerProduct = 1;

            ShopifyStoreSourceFiles sources = WriteStore(
                products: new[]
                {
                    "p1,Widget,/products/widget,sku1,10.00,5,Color,Red",
                    "p1,Widget,/products/widget,sku2,12.00,3,Color,Blue"
                },
                customers: new[] { "c1,buyer@example.com,yes" },
                orders: new[] { "o1,1001,2024-01-01,c1,USD,22.00" },
                orderItems: new[] { "o1,sku1,1,10.00", "o1,sku2,1,12.00" },
                collections: new[] { "col1,Featured,/collections/featured,featured" });

            ShopifyStoreRunReport report = await ShopifyStoreMigrationRecipe.DryRunAsync(recipe, sources, new InMemoryShopifyStoreTarget());

            Assert.Contains(report.Rejections, rejection =>
                string.Equals(rejection.Reason, ShopifyStoreRejectionReasons.VariantLimit, StringComparison.Ordinal));
        }

        private static void WriteCsv(string path, string header, IEnumerable<string> rows)
        {
            List<string> lines = new List<string> { header };
            lines.AddRange(rows);
            File.WriteAllText(path, string.Join("\n", lines) + "\n");
        }

        private static ShopifyStoreSourceFiles WriteStore(
            string[] products,
            string[] customers,
            string[] orders,
            string[] orderItems,
            string[] collections)
        {
            string directory = Path.Combine(Path.GetTempPath(), "shopify-recipe-write-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            WriteCsv(Path.Combine(directory, "products.csv"), ProductHeader, products);
            WriteCsv(Path.Combine(directory, "customers.csv"), CustomerHeader, customers);
            WriteCsv(Path.Combine(directory, "orders.csv"), OrderHeader, orders);
            WriteCsv(Path.Combine(directory, "orderItems.csv"), OrderItemHeader, orderItems);
            WriteCsv(Path.Combine(directory, "collections.csv"), CollectionHeader, collections);
            return new ShopifyStoreSourceFiles(
                Path.Combine(directory, "products.csv"),
                Path.Combine(directory, "customers.csv"),
                Path.Combine(directory, "orders.csv"),
                Path.Combine(directory, "orderItems.csv"),
                Path.Combine(directory, "collections.csv"));
        }

        private static Dictionary<string, string> CollectionMap(params string[] fields)
        {
            return ProductMap(fields);
        }

        private static ShopifyStoreRecipeSpec CreateRecipe(
            Dictionary<string, string> products,
            Dictionary<string, string> customers,
            Dictionary<string, string> orders,
            Dictionary<string, string> orderItems,
            Dictionary<string, string> collections)
        {
            ShopifyStoreRecipeSpec recipe = new ShopifyStoreRecipeSpec
            {
                RecipeVersion = ShopifyStoreRecipeSpec.SupportedRecipeVersion,
                Name = "Test recipe",
                SourcePlatform = "Test",
                StoreCurrency = "USD",
                Limits = new ShopifyStoreLimits
                {
                    MaxOptionsPerProduct = 3,
                    MaxValuesPerOption = 10,
                    MaxVariantsPerProduct = 10
                },
                Matching = new ShopifyStoreMatchingOptions
                {
                    Threshold = 0.8,
                    AmbiguityMargin = 0.05,
                    MaxBucketSize = 100
                },
                ReconciliationTolerance = 0.01m,
                MarketingConsent = new ShopifyStoreConsentOptions
                {
                    TrueValues = new List<string> { "yes" },
                    FalseValues = new List<string> { "no", "" }
                }
            };
            recipe.ColumnMaps.Products = products;
            recipe.ColumnMaps.Customers = customers;
            recipe.ColumnMaps.Orders = orders;
            recipe.ColumnMaps.OrderItems = orderItems;
            recipe.ColumnMaps.Collections = collections;
            return recipe;
        }

        private static Dictionary<string, string> CustomerMap(params string[] fields)
        {
            return ProductMap(fields);
        }

        private static Dictionary<string, string> OrderItemMap(params string[] fields)
        {
            return ProductMap(fields);
        }

        private static Dictionary<string, string> OrderMap(params string[] fields)
        {
            return ProductMap(fields);
        }

        private static Dictionary<string, string> ProductMap(params string[] fields)
        {
            Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string field in fields)
            {
                map.Add(field, field);
            }

            return map;
        }
    }

    internal sealed class InterruptibleTarget : IShopifyStoreTarget
    {
        private readonly int failAfter;
        private readonly InMemoryShopifyStoreTarget inner = new InMemoryShopifyStoreTarget();

        public InterruptibleTarget(int failAfter)
        {
            this.failAfter = failAfter;
        }

        public int SuccessfulWrites { get; private set; }

        public InMemoryShopifyStoreTarget Target => inner;

        public string TargetId => "interruptible";

        public Task<ShopifyCollection?> FindCollectionAsync(string sourceId, CancellationToken cancellationToken = default)
        {
            return inner.FindCollectionAsync(sourceId, cancellationToken);
        }

        public Task<ShopifyCustomer?> FindCustomerAsync(string sourceId, CancellationToken cancellationToken = default)
        {
            return inner.FindCustomerAsync(sourceId, cancellationToken);
        }

        public Task<ShopifyImportedOrder?> FindImportedOrderAsync(string sourceOrderId, CancellationToken cancellationToken = default)
        {
            return inner.FindImportedOrderAsync(sourceOrderId, cancellationToken);
        }

        public Task<ShopifyProduct?> FindProductAsync(string sourceId, CancellationToken cancellationToken = default)
        {
            return inner.FindProductAsync(sourceId, cancellationToken);
        }

        public Task<ShopifyRedirect?> FindRedirectAsync(string oldPath, CancellationToken cancellationToken = default)
        {
            return inner.FindRedirectAsync(oldPath, cancellationToken);
        }

        public Task<ShopifyStoreWriteOutcome> ImportOrderHistoryAsync(ShopifyImportedOrder order, CancellationToken cancellationToken = default)
        {
            return WriteAsync(() => inner.ImportOrderHistoryAsync(order, cancellationToken));
        }

        public Task<ShopifyStoreWriteOutcome> UpsertCollectionAsync(ShopifyCollection collection, CancellationToken cancellationToken = default)
        {
            return WriteAsync(() => inner.UpsertCollectionAsync(collection, cancellationToken));
        }

        public Task<ShopifyStoreWriteOutcome> UpsertCustomerAsync(ShopifyCustomer customer, CancellationToken cancellationToken = default)
        {
            return WriteAsync(() => inner.UpsertCustomerAsync(customer, cancellationToken));
        }

        public Task<ShopifyStoreWriteOutcome> UpsertProductAsync(ShopifyProduct product, CancellationToken cancellationToken = default)
        {
            return WriteAsync(() => inner.UpsertProductAsync(product, cancellationToken));
        }

        public Task<ShopifyStoreWriteOutcome> UpsertRedirectAsync(ShopifyRedirect redirect, CancellationToken cancellationToken = default)
        {
            return WriteAsync(() => inner.UpsertRedirectAsync(redirect, cancellationToken));
        }

        private async Task<ShopifyStoreWriteOutcome> WriteAsync(Func<Task<ShopifyStoreWriteOutcome>> write)
        {
            ShopifyStoreWriteOutcome outcome = await write().ConfigureAwait(false);
            SuccessfulWrites++;
            if (SuccessfulWrites > failAfter)
            {
                throw new InvalidOperationException("The target failed after the checkpoint boundary.");
            }

            return outcome;
        }
    }
}
