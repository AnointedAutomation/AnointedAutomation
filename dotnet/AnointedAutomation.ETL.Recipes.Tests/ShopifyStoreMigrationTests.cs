// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using AnointedAutomation.ETL.Recipes;
using Xunit;

namespace AnointedAutomation.ETL.Recipes.Tests
{
    public sealed class ShopifyStoreMigrationTests : IDisposable
    {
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
                ProductMap("productId", "title", "oldPath", "sku", "price", "inventoryQuantity"),
                CustomerMap("customerId", "email", "marketingConsent"),
                OrderMap("orderId", "orderNumber", "orderDate", "customerId", "currency", "total"),
                OrderItemMap("orderId", "sku", "quantity", "unitPrice"),
                CollectionMap("collectionId", "title", "oldPath"));

            List<string> productRows = new List<string>(10000);
            for (int index = 1; index <= 5000; index++)
            {
                string id = "p" + index.ToString(System.Globalization.CultureInfo.InvariantCulture);
                string path = "/products/" + id;
                productRows.Add(id + ",Product " + index.ToString(System.Globalization.CultureInfo.InvariantCulture) + "," + path + "," + id + "-s,10.00,1");
                productRows.Add(id + ",Product " + index.ToString(System.Globalization.CultureInfo.InvariantCulture) + "," + path + "," + id + "-m,12.00,2");
            }
            WriteCsv(Path.Combine(directory, "products.csv"), "productId,title,oldPath,sku,price,inventoryQuantity", productRows);

            List<string> customerRows = new List<string>(10000);
            for (int index = 1; index <= 10000; index++)
            {
                string id = "c" + index.ToString(System.Globalization.CultureInfo.InvariantCulture);
                customerRows.Add(id + ",user" + index.ToString(System.Globalization.CultureInfo.InvariantCulture) + "@example.com,yes");
            }
            WriteCsv(Path.Combine(directory, "customers.csv"), "customerId,email,marketingConsent", customerRows);

            WriteCsv(Path.Combine(directory, "collections.csv"),
                "collectionId,title,oldPath",
                new[] { "col1,Featured,/collections/featured", "col2,Sale,/collections/sale" });

            List<string> orderRows = new List<string>(10000);
            List<string> orderItemRows = new List<string>(10000);
            for (int index = 1; index <= 10000; index++)
            {
                string orderId = "o" + index.ToString(System.Globalization.CultureInfo.InvariantCulture);
                string customerId = "c" + index.ToString(System.Globalization.CultureInfo.InvariantCulture);
                string productIndex = ((index - 1) % 5000 + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
                string sku = "p" + productIndex + "-s";
                orderRows.Add(orderId + "," + (1000 + index).ToString(System.Globalization.CultureInfo.InvariantCulture) + ",2024-01-01," + customerId + ",USD,10.00");
                orderItemRows.Add(orderId + "," + sku + ",1,10.00");
            }
            WriteCsv(Path.Combine(directory, "orders.csv"), "orderId,orderNumber,orderDate,customerId,currency,total", orderRows);
            WriteCsv(Path.Combine(directory, "orderItems.csv"), "orderId,sku,quantity,unitPrice", orderItemRows);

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
            Assert.Equal(5000, target.Products.Count);
            Assert.Equal(10000, target.Customers.Count);
            Assert.Equal(10000, target.ImportedOrders.Count);
            Assert.Equal(5002, target.Redirects.Count);
        }

        [Fact]
        public async Task Apply_MigratesSyntheticStoreWithExactCountsAndRedirects()
        {
            ShopifyStoreRecipeSpec recipe = CreateRecipe(
                ProductMap("productId", "title", "oldPath", "sku", "price", "inventoryQuantity"),
                CustomerMap("customerId", "email", "marketingConsent"),
                OrderMap("orderId", "orderNumber", "orderDate", "customerId", "currency", "total"),
                OrderItemMap("orderId", "sku", "quantity", "unitPrice"),
                CollectionMap("collectionId", "title", "oldPath"));

            WriteCsv(Path.Combine(directory, "products.csv"),
                "productId,title,oldPath,sku,price,inventoryQuantity",
                new[]
                {
                    "p1,Widget,/products/widget,sku1,10.00,5",
                    "p1,Widget,/products/widget,sku2,12.00,3"
                });
            WriteCsv(Path.Combine(directory, "customers.csv"),
                "customerId,email,marketingConsent",
                new[] { "c1,buyer@example.com,yes" });
            WriteCsv(Path.Combine(directory, "collections.csv"),
                "collectionId,title,oldPath",
                new[] { "col1,Featured,/collections/featured" });
            WriteCsv(Path.Combine(directory, "orders.csv"),
                "orderId,orderNumber,orderDate,customerId,currency,total",
                new[] { "o1,1001,2024-01-01,c1,USD,22.00" });
            WriteCsv(Path.Combine(directory, "orderItems.csv"),
                "orderId,sku,quantity,unitPrice",
                new[] { "o1,sku1,1,10.00", "o1,sku2,1,12.00" });

            ShopifyStoreSourceFiles sources = new ShopifyStoreSourceFiles(
                Path.Combine(directory, "products.csv"),
                Path.Combine(directory, "customers.csv"),
                Path.Combine(directory, "orders.csv"),
                Path.Combine(directory, "orderItems.csv"),
                Path.Combine(directory, "collections.csv"));

            InMemoryShopifyStoreTarget target = new InMemoryShopifyStoreTarget();
            InMemoryShopifyStoreCheckpointStore checkpoint = new InMemoryShopifyStoreCheckpointStore();
            string planHash = ShopifyStoreMigrationRecipe.ComputePlanHash(recipe, sources);
            ShopifyStoreApproval approval = new ShopifyStoreApproval(planHash);
            ShopifyStoreApplyRequest request = new ShopifyStoreApplyRequest(
                recipe,
                sources,
                target,
                Path.Combine(directory, "artifacts"),
                approval,
                checkpoint);

            ShopifyStoreApplyResult result = await ShopifyStoreMigrationRecipe.ApplyAsync(request);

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

            ShopifyStoreApplyResult rerun = await ShopifyStoreMigrationRecipe.ApplyAsync(request);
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
        }

        [Fact]
        public async Task Apply_ResumesFromCheckpointWithoutLosingCompletedWrites()
        {
            ShopifyStoreRecipeSpec recipe = CreateRecipe(
                ProductMap("productId", "title", "oldPath", "sku", "price", "inventoryQuantity"),
                CustomerMap("customerId", "email", "marketingConsent"),
                OrderMap("orderId", "orderNumber", "orderDate", "customerId", "currency", "total"),
                OrderItemMap("orderId", "sku", "quantity", "unitPrice"),
                CollectionMap("collectionId", "title", "oldPath"));

            WriteCsv(Path.Combine(directory, "products.csv"),
                "productId,title,oldPath,sku,price,inventoryQuantity",
                new[] { "p1,Widget,/products/widget,sku1,10.00,5" });
            WriteCsv(Path.Combine(directory, "customers.csv"),
                "customerId,email,marketingConsent",
                new[] { "c1,buyer@example.com,yes" });
            WriteCsv(Path.Combine(directory, "collections.csv"),
                "collectionId,title,oldPath",
                new[] { "col1,Featured,/collections/featured" });
            WriteCsv(Path.Combine(directory, "orders.csv"),
                "orderId,orderNumber,orderDate,customerId,currency,total",
                new[] { "o1,1001,2024-01-01,c1,USD,10.00" });
            WriteCsv(Path.Combine(directory, "orderItems.csv"),
                "orderId,sku,quantity,unitPrice",
                new[] { "o1,sku1,1,10.00" });

            ShopifyStoreSourceFiles sources = new ShopifyStoreSourceFiles(
                Path.Combine(directory, "products.csv"),
                Path.Combine(directory, "customers.csv"),
                Path.Combine(directory, "orders.csv"),
                Path.Combine(directory, "orderItems.csv"),
                Path.Combine(directory, "collections.csv"));

            InMemoryShopifyStoreTarget target = new InMemoryShopifyStoreTarget();
            InMemoryShopifyStoreCheckpointStore checkpoint = new InMemoryShopifyStoreCheckpointStore();
            ShopifyProduct product = new ShopifyProduct(
                "p1",
                "Widget",
                "/products/widget",
                "widget",
                null,
                null,
                new List<ShopifyProductOption>(),
                new List<ShopifyProductVariant>
                {
                    new ShopifyProductVariant("sku1", 10m, null, null, 5, new List<ShopifyVariantOption>())
                },
                new List<ShopifyProductImage>());
            await target.UpsertProductAsync(product);
            string resumePlanHash = ShopifyStoreMigrationRecipe.ComputePlanHash(recipe, sources);
            await checkpoint.AppendCompletedKeyAsync(resumePlanHash, "product:p1");

            string planHash = ShopifyStoreMigrationRecipe.ComputePlanHash(recipe, sources);
            ShopifyStoreApplyRequest request = new ShopifyStoreApplyRequest(
                recipe,
                sources,
                target,
                Path.Combine(directory, "artifacts"),
                new ShopifyStoreApproval(planHash),
                checkpoint);

            ShopifyStoreApplyResult result = await ShopifyStoreMigrationRecipe.ApplyAsync(request);

            Assert.Equal(1, result.Report.Summary.Products.Resumed);
            Assert.Equal(0, result.Report.Summary.Products.Created);
            Assert.Single(target.Products);
            Assert.Single(target.Collections);
            Assert.Single(target.Customers);
            Assert.Single(target.ImportedOrders);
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
            WriteCsv(Path.Combine(directory, "customers.csv"),
                "customerId,email,marketingConsent",
                new[] { "c1,buyer@example.com,yes" });
            WriteCsv(Path.Combine(directory, "collections.csv"),
                "collectionId,title,oldPath",
                new[] { "col1,Featured,/collections/featured" });
            WriteCsv(Path.Combine(directory, "orders.csv"),
                "orderId,orderNumber,orderDate,customerId,currency,total",
                new[] { "o1,1001,2024-01-01,c1,USD,10.00" });
            WriteCsv(Path.Combine(directory, "orderItems.csv"),
                "orderId,sku,quantity,unitPrice",
                new[] { "o1,sku1,1,10.00" });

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

            WriteCsv(Path.Combine(directory, "products.csv"),
                "productId,title,oldPath,sku,price,inventoryQuantity",
                new[]
                {
                    "p1,Widget,/products/widget,sku1,10.00,5",
                    "p2,Other,/products/other,sku1,10.00,5"
                });
            WriteCsv(Path.Combine(directory, "customers.csv"),
                "customerId,email,marketingConsent",
                new[] { "c1,buyer@example.com,yes" });
            WriteCsv(Path.Combine(directory, "collections.csv"),
                "collectionId,title,oldPath",
                new[] { "col1,Featured,/collections/featured" });
            WriteCsv(Path.Combine(directory, "orders.csv"),
                "orderId,orderNumber,orderDate,customerId,currency,total",
                new[] { "o1,1001,2024-01-01,c1,USD,10.00" });
            WriteCsv(Path.Combine(directory, "orderItems.csv"),
                "orderId,sku,quantity,unitPrice",
                new[] { "o1,sku1,1,10.00" });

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

            WriteCsv(Path.Combine(directory, "products.csv"),
                "productId,title,oldPath,sku,price,inventoryQuantity,option1Name,option1Value,option2Name,option2Value,option3Name,option3Value,option4Name,option4Value",
                new[] { "p1,Widget,/products/widget,sku1,10.00,5,Color,Red,Size,S,Shape,Square,Material,Cotton" });
            WriteCsv(Path.Combine(directory, "customers.csv"),
                "customerId,email,marketingConsent",
                new[] { "c1,buyer@example.com,yes" });
            WriteCsv(Path.Combine(directory, "collections.csv"),
                "collectionId,title,oldPath",
                new[] { "col1,Featured,/collections/featured" });
            WriteCsv(Path.Combine(directory, "orders.csv"),
                "orderId,orderNumber,orderDate,customerId,currency,total",
                new[] { "o1,1001,2024-01-01,c1,USD,10.00" });
            WriteCsv(Path.Combine(directory, "orderItems.csv"),
                "orderId,sku,quantity,unitPrice",
                new[] { "o1,sku1,1,10.00" });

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
                string.Equals(rejection.Reason, ShopifyStoreRejectionReasons.OptionLimit, StringComparison.Ordinal));
        }

        [Fact]
        public async Task DryRun_RejectsVariantLimitPerRowWithReason()
        {
            ShopifyStoreRecipeSpec recipe = CreateRecipe(
                ProductMap("productId", "title", "oldPath", "sku", "price", "inventoryQuantity"),
                CustomerMap("customerId", "email", "marketingConsent"),
                OrderMap("orderId", "orderNumber", "orderDate", "customerId", "currency", "total"),
                OrderItemMap("orderId", "sku", "quantity", "unitPrice"),
                CollectionMap("collectionId", "title", "oldPath"));
            recipe.Limits.MaxVariantsPerProduct = 1;

            WriteCsv(Path.Combine(directory, "products.csv"),
                "productId,title,oldPath,sku,price,inventoryQuantity",
                new[]
                {
                    "p1,Widget,/products/widget,sku1,10.00,5",
                    "p1,Widget,/products/widget,sku2,12.00,3"
                });
            WriteCsv(Path.Combine(directory, "customers.csv"),
                "customerId,email,marketingConsent",
                new[] { "c1,buyer@example.com,yes" });
            WriteCsv(Path.Combine(directory, "collections.csv"),
                "collectionId,title,oldPath",
                new[] { "col1,Featured,/collections/featured" });
            WriteCsv(Path.Combine(directory, "orders.csv"),
                "orderId,orderNumber,orderDate,customerId,currency,total",
                new[] { "o1,1001,2024-01-01,c1,USD,22.00" });
            WriteCsv(Path.Combine(directory, "orderItems.csv"),
                "orderId,sku,quantity,unitPrice",
                new[] { "o1,sku1,1,10.00", "o1,sku2,1,12.00" });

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
                string.Equals(rejection.Reason, ShopifyStoreRejectionReasons.VariantLimit, StringComparison.Ordinal));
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
                    FalseValues = new List<string> { "no" }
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

        private static void WriteCsv(string path, string header, IEnumerable<string> rows)
        {
            List<string> lines = new List<string> { header };
            lines.AddRange(rows);
            File.WriteAllText(path, string.Join("\n", lines) + "\n");
        }
    }

}
