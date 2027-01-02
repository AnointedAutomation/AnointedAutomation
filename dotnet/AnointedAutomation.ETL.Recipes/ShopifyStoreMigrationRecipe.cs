// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.ETL;
using AnointedAutomation.Logging;
using AnointedAutomation.Reconciliation;
using AnointedAutomation.Reporting;

namespace AnointedAutomation.ETL.Recipes
{
    /// <summary>
    /// The Shopify store migration recipe. It composes the existing ETL, DataMapper, DataQuality, Matching,
    /// Reporting and Reconciliation packages; preview and dry-run are read-only and an apply run requires the exact
    /// approved plan hash.
    /// </summary>
    public static class ShopifyStoreMigrationRecipe
    {

        /// <summary>
        /// Applies the exact approved plan, resuming from the checkpoint store and writing the report artifacts.
        /// The target writes, checkpoints and artifacts never contain live orders, passwords or payment data.
        /// </summary>
        /// <param name="request">The approved apply request.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The apply report and artifact paths.</returns>
        /// <exception cref="ShopifyStoreRecipeApprovalException">The approved hash does not match the exact current plan.</exception>
        public static async Task<ShopifyStoreApplyResult> ApplyAsync(
            ShopifyStoreApplyRequest request,
            CancellationToken cancellationToken = default)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            cancellationToken.ThrowIfCancellationRequested();
            ShopifyStoreLoadedInputs inputs = ShopifyStoreInputLoader.Load(request.Recipe, request.Sources);
            ShopifyStorePlan plan = ShopifyStorePlanBuilder.Build(inputs);
            string planHash = plan.Inputs.PlanHash;
            if (!string.Equals(request.Approval.ApprovedPlanHash, planHash, StringComparison.Ordinal))
            {
                throw new ShopifyStoreRecipeApprovalException("The approved plan hash does not match the current recipe and input plan.");
            }

            IReadOnlySet<string> completed = await request.CheckpointStore.LoadCompletedKeysAsync(planHash, cancellationToken).ConfigureAwait(false);
            OutcomeCounts products = new OutcomeCounts();
            OutcomeCounts collections = new OutcomeCounts();
            OutcomeCounts redirects = new OutcomeCounts();
            OutcomeCounts customers = new OutcomeCounts();
            OutcomeCounts orders = new OutcomeCounts();
            await ProcessStageAsync<ShopifyProduct>((plan.Products, planHash, "product", product => product.SourceId, request.Target.UpsertProductAsync, completed, request.CheckpointStore, products, cancellationToken, request.Target.TargetId, null, null)).ConfigureAwait(false);
            await ProcessStageAsync<ShopifyCollection>((plan.Collections, planHash, "collection", collection => collection.SourceId, request.Target.UpsertCollectionAsync, completed, request.CheckpointStore, collections, cancellationToken, request.Target.TargetId, null, null)).ConfigureAwait(false);
            await ProcessStageAsync<ShopifyRedirect>((plan.Redirects, planHash, "redirect", redirect => redirect.OldPath, request.Target.UpsertRedirectAsync, completed, request.CheckpointStore, redirects, cancellationToken, request.Target.TargetId, null, null)).ConfigureAwait(false);
            await ProcessStageAsync<ShopifyCustomer>((plan.Customers, planHash, "customer", customer => customer.SourceId, request.Target.UpsertCustomerAsync, completed, request.CheckpointStore, customers, cancellationToken, request.Target.TargetId, null, null)).ConfigureAwait(false);

            OutcomeCounts orderItems = await ApplyOrdersAsync(plan, planHash, completed, request.CheckpointStore, request.Target, orders, cancellationToken).ConfigureAwait(false);

            ShopifyStoreRunSummary summary = BuildSummary(plan, products, collections, redirects, customers, orders, orderItems);
            string summaryCsv = BuildSummaryCsv(summary);
            ShopifyStoreRunReport report = CreateApplyReport(plan, summary, summaryCsv);
            ShopifyStoreArtifacts artifacts = await WriteArtifactsAsync(plan, report, request.ArtifactDirectory, cancellationToken).ConfigureAwait(false);
            return new ShopifyStoreApplyResult(report, artifacts);
        }

        /// <summary>Computes the exact plan hash binding the recipe and every input file's content.</summary>
        /// <param name="recipe">The validated recipe.</param>
        /// <param name="sources">The source CSV files.</param>
        /// <returns>The uppercase SHA-256 plan hash.</returns>
        public static string ComputePlanHash(ShopifyStoreRecipeSpec recipe, ShopifyStoreSourceFiles sources)
        {
            return ShopifyStoreInputLoader.ComputePlanHash(recipe, sources);
        }

        /// <summary>
        /// Maps, validates and reports created, updated, unchanged and rejected records without writing to the
        /// target or the artifact directory.
        /// </summary>
        /// <param name="recipe">The validated recipe.</param>
        /// <param name="sources">The source CSV files.</param>
        /// <param name="target">The read-only target used to classify created, updated and unchanged records.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The dry-run report.</returns>
        public static async Task<ShopifyStoreRunReport> DryRunAsync(
            ShopifyStoreRecipeSpec recipe,
            ShopifyStoreSourceFiles sources,
            IShopifyStoreTarget target,
            CancellationToken cancellationToken = default)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            cancellationToken.ThrowIfCancellationRequested();
            ShopifyStoreLoadedInputs inputs = ShopifyStoreInputLoader.Load(recipe, sources);
            ShopifyStorePlan plan = ShopifyStorePlanBuilder.Build(inputs);
            OutcomeCounts products = new OutcomeCounts();
            OutcomeCounts collections = new OutcomeCounts();
            OutcomeCounts redirects = new OutcomeCounts();
            OutcomeCounts customers = new OutcomeCounts();
            OutcomeCounts orders = new OutcomeCounts();
            OutcomeCounts orderItems = new OutcomeCounts();
            for (int index = 0; index < plan.Products.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                ShopifyProduct product = plan.Products[index];
                ShopifyProduct? existing = await target.FindProductAsync(product.SourceId, cancellationToken).ConfigureAwait(false);
                Classify(products, existing, product);
            }

            for (int index = 0; index < plan.Collections.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                ShopifyCollection collection = plan.Collections[index];
                ShopifyCollection? existing = await target.FindCollectionAsync(collection.SourceId, cancellationToken).ConfigureAwait(false);
                Classify(collections, existing, collection);
            }

            for (int index = 0; index < plan.Redirects.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                ShopifyRedirect redirect = plan.Redirects[index];
                ShopifyRedirect? existing = await target.FindRedirectAsync(redirect.OldPath, cancellationToken).ConfigureAwait(false);
                Classify(redirects, existing, redirect);
            }

            for (int index = 0; index < plan.Customers.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                ShopifyCustomer customer = plan.Customers[index];
                ShopifyCustomer? existing = await target.FindCustomerAsync(customer.SourceId, cancellationToken).ConfigureAwait(false);
                Classify(customers, existing, customer);
            }

            await ClassifyOrderItemsAsync(plan, target, orders, orderItems, cancellationToken).ConfigureAwait(false);

            ShopifyStoreRunSummary summary = BuildSummary(plan, products, collections, redirects, customers, orders, orderItems);
            string summaryCsv = BuildSummaryCsv(summary);
            ShopifyStoreRunReport report = new ShopifyStoreRunReport(
                ShopifyStoreRecipeMode.DryRun,
                plan.Inputs.PlanHash,
                plan.Inputs.RecipeHash,
                summary,
                plan.Redirects,
                plan.Rejections,
                plan.DuplicateCandidates,
                plan.Reconciliation,
                summaryCsv);
            report.SkippedDuplicateBuckets = plan.SkippedDuplicateBuckets;
            return report;
        }
        /// <summary>Reads and profiles the recipe inputs without mapping or writing anything.</summary>
        /// <param name="recipe">The validated recipe.</param>
        /// <param name="sources">The source CSV files.</param>
        /// <returns>The read-only profile of the recipe and its inputs.</returns>
        public static ShopifyStoreProfile Preview(ShopifyStoreRecipeSpec recipe, ShopifyStoreSourceFiles sources)
        {
            ShopifyStoreLoadedInputs inputs = ShopifyStoreInputLoader.Load(recipe, sources);
            return ShopifyStoreInputLoader.BuildProfile(inputs);
        }

        private static void AddSummaryRow(List<IReadOnlyDictionary<string, object?>> rows, string entity, ShopifyStoreEntitySummary summary)
        {
            Dictionary<string, object?> row = new Dictionary<string, object?>(StringComparer.Ordinal);
            row.Add("entity", entity);
            row.Add("sourceRows", summary.SourceRows);
            row.Add("accepted", summary.Accepted);
            row.Add("rejected", summary.Rejected);
            row.Add("created", summary.Created);
            row.Add("updated", summary.Updated);
            row.Add("unchanged", summary.Unchanged);
            row.Add("resumed", summary.Resumed);
            rows.Add(row);
        }

        private static async Task<OutcomeCounts> ApplyOrdersAsync(
            ShopifyStorePlan plan,
            string planHash,
            IReadOnlySet<string> completed,
            IShopifyStoreCheckpointStore checkpointStore,
            IShopifyStoreTarget target,
            OutcomeCounts orders,
            CancellationToken cancellationToken)
        {
            OutcomeCounts orderItems = new OutcomeCounts();
            await ProcessStageAsync<ShopifyImportedOrder>((plan.Orders, planHash, "order", order => order.SourceOrderId, target.ImportOrderHistoryAsync, completed, checkpointStore, orders, cancellationToken, target.TargetId, (order, outcome) => CountOrderItemOutcome(orderItems, order, outcome), order => CountOrderItemResumed(orderItems, order))).ConfigureAwait(false);
            return orderItems;
        }

        private static List<CsvRecord> BuildDuplicateRecords(ShopifyStorePlan plan)
        {
            List<CsvRecord> records = new List<CsvRecord>();
            records.Add(Row(1, "Entity", "FirstId", "SecondId", "Score"));
            for (int index = 0; index < plan.DuplicateCandidates.Count; index++)
            {
                ShopifyStoreDuplicateCandidate candidate = plan.DuplicateCandidates[index];
                records.Add(Row(
                    index + 2,
                    candidate.Entity,
                    candidate.FirstId,
                    candidate.SecondId,
                    ScoreText(candidate.Score)));
            }

            return records;
        }

        private static List<CsvRecord> BuildOrderItemRecords(ShopifyStorePlan plan)
        {
            List<CsvRecord> records = new List<CsvRecord>();
            records.Add(Row(1, "SourceOrderId", "Sku", "Title", "Quantity", "UnitPrice"));
            for (int orderIndex = 0; orderIndex < plan.Orders.Count; orderIndex++)
            {
                ShopifyImportedOrder order = plan.Orders[orderIndex];
                for (int itemIndex = 0; itemIndex < order.LineItems.Count; itemIndex++)
                {
                    ShopifyImportedOrderLine item = order.LineItems[itemIndex];
                    string? title = item.Title;
                    if (title == null)
                    {
                        title = string.Empty;
                    }

                    records.Add(Row(
                        records.Count + 1,
                        order.SourceOrderId,
                        item.Sku,
                        title,
                        item.Quantity.ToString(CultureInfo.InvariantCulture),
                        DecimalText(item.UnitPrice)));
                }
            }

            return records;
        }

        private static List<CsvRecord> BuildOrderRecords(ShopifyStorePlan plan)
        {
            List<CsvRecord> records = new List<CsvRecord>();
            records.Add(Row(1, "SourceOrderId", "OrderNumber", "CustomerId", "Currency", "OrderDateUtc", "Total", "IsImported", "Status"));
            for (int index = 0; index < plan.Orders.Count; index++)
            {
                ShopifyImportedOrder order = plan.Orders[index];
                records.Add(Row(
                    index + 2,
                    order.SourceOrderId,
                    order.OrderNumber,
                    order.CustomerId,
                    order.Currency,
                    order.OrderDateUtc,
                    DecimalText(order.Total),
                    order.IsImported ? "true" : "false",
                    order.Status));
            }

            return records;
        }

        private static List<CsvRecord> BuildReconciliationRecords(ShopifyStorePlan plan)
        {
            List<CsvRecord> records = new List<CsvRecord>();
            records.Add(Row(1, "Outcome", "LeftIds", "RightIds", "Difference"));
            for (int index = 0; index < plan.Reconciliation.Matched.Count; index++)
            {
                MatchedPair pair = plan.Reconciliation.Matched[index];
                records.Add(Row(records.Count + 1, "matched", pair.LeftId, pair.RightId, DecimalText(pair.Difference)));
            }

            for (int index = 0; index < plan.Reconciliation.UnmatchedLeft.Count; index++)
            {
                records.Add(Row(records.Count + 1, "unmatched-left", plan.Reconciliation.UnmatchedLeft[index], string.Empty, string.Empty));
            }

            for (int index = 0; index < plan.Reconciliation.UnmatchedRight.Count; index++)
            {
                records.Add(Row(records.Count + 1, "unmatched-right", string.Empty, plan.Reconciliation.UnmatchedRight[index], string.Empty));
            }

            for (int index = 0; index < plan.Reconciliation.Conflicts.Count; index++)
            {
                ReconConflict conflict = plan.Reconciliation.Conflicts[index];
                records.Add(Row(
                    records.Count + 1,
                    "conflict",
                    string.Join(";", conflict.LeftIds),
                    string.Join(";", conflict.RightIds),
                    DecimalText(conflict.SmallestAbsoluteDifference)));
            }

            for (int index = 0; index < plan.Reconciliation.Ambiguous.Count; index++)
            {
                AmbiguousSet set = plan.Reconciliation.Ambiguous[index];
                records.Add(Row(
                    records.Count + 1,
                    "ambiguous",
                    string.Join(";", set.LeftIds),
                    string.Join(";", set.RightIds),
                    string.Empty));
            }

            return records;
        }

        private static List<CsvRecord> BuildRedirectRecords(ShopifyStorePlan plan)
        {
            List<CsvRecord> records = new List<CsvRecord>();
            records.Add(Row(1, "OldPath", "NewPath"));
            for (int index = 0; index < plan.Redirects.Count; index++)
            {
                ShopifyRedirect redirect = plan.Redirects[index];
                records.Add(Row(index + 2, redirect.OldPath, redirect.NewPath));
            }

            return records;
        }

        private static List<CsvRecord> BuildRejectionRecords(ShopifyStorePlan plan)
        {
            List<CsvRecord> records = new List<CsvRecord>();
            records.Add(Row(1, "Entity", "SourceRow", "SourceId", "Reason", "Detail"));
            for (int index = 0; index < plan.Rejections.Count; index++)
            {
                ShopifyStoreRejection rejection = plan.Rejections[index];
                records.Add(Row(
                    index + 2,
                    rejection.Entity,
                    rejection.SourceRow.ToString(CultureInfo.InvariantCulture),
                    rejection.SourceId,
                    rejection.Reason,
                    rejection.Detail));
            }

            return records;
        }

        private static ShopifyStoreRunSummary BuildSummary(
            ShopifyStorePlan plan,
            OutcomeCounts products,
            OutcomeCounts collections,
            OutcomeCounts redirects,
            OutcomeCounts customers,
            OutcomeCounts orders,
            OutcomeCounts orderItems)
        {
            int productRejected = CountRejections(plan.Rejections, "product");
            int collectionRejected = CountRejections(plan.Rejections, "collection");
            int customerRejected = CountRejections(plan.Rejections, "customer");
            int orderRejected = CountRejections(plan.Rejections, "order");
            int itemRejected = CountRejections(plan.Rejections, "orderItem");
            int acceptedVariants = 0;
            for (int index = 0; index < plan.Products.Count; index++)
            {
                acceptedVariants += plan.Products[index].Variants.Count;
            }

            ShopifyStoreEntitySummary productSummary = new ShopifyStoreEntitySummary(
                plan.ProductRows,
                plan.Products.Count,
                productRejected,
                products.Created,
                products.Updated,
                products.Unchanged,
                products.Resumed);
            ShopifyStoreEntitySummary collectionSummary = new ShopifyStoreEntitySummary(
                plan.CollectionRows,
                plan.Collections.Count,
                collectionRejected,
                collections.Created,
                collections.Updated,
                collections.Unchanged,
                collections.Resumed);
            ShopifyStoreEntitySummary customerSummary = new ShopifyStoreEntitySummary(
                plan.CustomerRows,
                plan.Customers.Count,
                customerRejected,
                customers.Created,
                customers.Updated,
                customers.Unchanged,
                customers.Resumed);
            ShopifyStoreEntitySummary orderSummary = new ShopifyStoreEntitySummary(
                plan.OrderRows,
                plan.Orders.Count,
                orderRejected,
                orders.Created,
                orders.Updated,
                orders.Unchanged,
                orders.Resumed);
            ShopifyStoreEntitySummary itemSummary = new ShopifyStoreEntitySummary(
                plan.OrderItemRows,
                plan.AcceptedOrderItemRows,
                itemRejected,
                orderItems.Created,
                orderItems.Updated,
                orderItems.Unchanged,
                orderItems.Resumed);
            ShopifyStoreEntitySummary redirectSummary = new ShopifyStoreEntitySummary(
                plan.Redirects.Count,
                plan.Redirects.Count,
                0,
                redirects.Created,
                redirects.Updated,
                redirects.Unchanged,
                redirects.Resumed);
            return new ShopifyStoreRunSummary(
                productSummary,
                customerSummary,
                orderSummary,
                itemSummary,
                collectionSummary,
                redirectSummary,
                acceptedVariants);
        }

        private static string BuildSummaryCsv(ShopifyStoreRunSummary summary)
        {
            List<IReadOnlyDictionary<string, object?>> rows = new List<IReadOnlyDictionary<string, object?>>();
            AddSummaryRow(rows, "products", summary.Products);
            AddSummaryRow(rows, "collections", summary.Collections);
            AddSummaryRow(rows, "redirects", summary.Redirects);
            AddSummaryRow(rows, "customers", summary.Customers);
            AddSummaryRow(rows, "orders", summary.Orders);
            AddSummaryRow(rows, "orderItems", summary.OrderItems);
            List<string> groupBy = new List<string> { "entity" };
            List<ReportColumn> columns = new List<ReportColumn>
            {
                ReportColumn.Key("entity", "Entity"),
                ReportColumn.Aggregate("SourceRows", AggregateKind.Sum, "sourceRows"),
                ReportColumn.Aggregate("Accepted", AggregateKind.Sum, "accepted"),
                ReportColumn.Aggregate("Rejected", AggregateKind.Sum, "rejected"),
                ReportColumn.Aggregate("Created", AggregateKind.Sum, "created"),
                ReportColumn.Aggregate("Updated", AggregateKind.Sum, "updated"),
                ReportColumn.Aggregate("Unchanged", AggregateKind.Sum, "unchanged"),
                ReportColumn.Aggregate("Resumed", AggregateKind.Sum, "resumed")
            };
            ReportDefinition definition = new ReportDefinition(groupBy, columns);
            ReportTable table = ReportBuilder.Build(definition, rows);
            ReportFormatter formatter = new ReportFormatter(CultureInfo.InvariantCulture, null);
            using (StringWriter writer = new StringWriter(CultureInfo.InvariantCulture))
            {
                CsvTableWriter.Write(table, formatter, writer);
                return writer.ToString();
            }
        }

        private static void Classify<T>(OutcomeCounts counts, T? existing, T incoming)
            where T : class
        {
            ClassifyOutcome(counts, existing, incoming);
        }

        private static async Task ClassifyOrderItemsAsync(
            ShopifyStorePlan plan,
            IShopifyStoreTarget target,
            OutcomeCounts orders,
            OutcomeCounts orderItems,
            CancellationToken cancellationToken)
        {
            for (int index = 0; index < plan.Orders.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                ShopifyImportedOrder order = plan.Orders[index];
                ShopifyImportedOrder? existing = await target.FindImportedOrderAsync(order.SourceOrderId, cancellationToken).ConfigureAwait(false);
                ShopifyStoreWriteOutcome outcome = ClassifyOutcome(orders, existing, order);
                switch (outcome)
                {
                    case ShopifyStoreWriteOutcome.Created:
                        orderItems.Created += order.LineItems.Count;
                        break;
                    case ShopifyStoreWriteOutcome.Updated:
                        orderItems.Updated += order.LineItems.Count;
                        break;
                    case ShopifyStoreWriteOutcome.Unchanged:
                        orderItems.Unchanged += order.LineItems.Count;
                        break;
                    default:
                        throw new ShopifyStoreRecipeException("The target returned Unknown for the order '" + order.SourceOrderId + "'.");
                }
            }
        }

        private static ShopifyStoreWriteOutcome ClassifyOutcome<T>(OutcomeCounts counts, T? existing, T incoming)
            where T : class
        {
            if (existing == null)
            {
                counts.Created++;
                return ShopifyStoreWriteOutcome.Created;
            }

            string existingJson = JsonSerializer.Serialize(existing);
            string incomingJson = JsonSerializer.Serialize(incoming);
            if (string.Equals(existingJson, incomingJson, StringComparison.Ordinal))
            {
                counts.Unchanged++;
                return ShopifyStoreWriteOutcome.Unchanged;
            }

            counts.Updated++;
            return ShopifyStoreWriteOutcome.Updated;
        }

        private static Task CountOrderItemOutcome(OutcomeCounts counts, ShopifyImportedOrder order, ShopifyStoreWriteOutcome outcome)
        {
            switch (outcome)
            {
                case ShopifyStoreWriteOutcome.Created:
                    counts.Created += order.LineItems.Count;
                    return Task.CompletedTask;
                case ShopifyStoreWriteOutcome.Updated:
                    counts.Updated += order.LineItems.Count;
                    return Task.CompletedTask;
                case ShopifyStoreWriteOutcome.Unchanged:
                    counts.Unchanged += order.LineItems.Count;
                    return Task.CompletedTask;
                default:
                    throw new ShopifyStoreRecipeException("The target returned Unknown for the order '" + order.SourceOrderId + "'.");
            }
        }

        private static Task CountOrderItemResumed(OutcomeCounts counts, ShopifyImportedOrder order)
        {
            counts.Resumed += order.LineItems.Count;
            return Task.CompletedTask;
        }

        private static void CountOutcome(OutcomeCounts counts, ShopifyStoreWriteOutcome outcome, string key)
        {
            switch (outcome)
            {
                case ShopifyStoreWriteOutcome.Created:
                    counts.Created++;
                    return;
                case ShopifyStoreWriteOutcome.Updated:
                    counts.Updated++;
                    return;
                case ShopifyStoreWriteOutcome.Unchanged:
                    counts.Unchanged++;
                    return;
                default:
                    throw new ShopifyStoreRecipeException("The target returned Unknown for the write of '" + key + "'.");
            }
        }

        private static int CountRejections(IReadOnlyList<ShopifyStoreRejection> rejections, string entity)
        {
            int count = 0;
            for (int index = 0; index < rejections.Count; index++)
            {
                if (string.Equals(rejections[index].Entity, entity, StringComparison.Ordinal))
                {
                    count++;
                }
            }

            return count;
        }

        private static ShopifyStoreRunReport CreateApplyReport(ShopifyStorePlan plan, ShopifyStoreRunSummary summary, string summaryCsv)
        {
            ShopifyStoreRunReport report = new ShopifyStoreRunReport(
                ShopifyStoreRecipeMode.Apply,
                plan.Inputs.PlanHash,
                plan.Inputs.RecipeHash,
                summary,
                plan.Redirects,
                plan.Rejections,
                plan.DuplicateCandidates,
                plan.Reconciliation,
                summaryCsv);
            report.SkippedDuplicateBuckets = plan.SkippedDuplicateBuckets;
            return report;
        }

        private static string CsvText(List<CsvRecord> records, bool spreadsheetSafe = false)
        {
            CsvOptions options = new CsvOptions { SpreadsheetSafe = spreadsheetSafe };
            using (StringWriter writer = new StringWriter(CultureInfo.InvariantCulture))
            {
                CsvRecordWriter.Write(writer, records, options);
                return writer.ToString();
            }
        }

        private static string DecimalText(decimal value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        private static Task ProcessStageAsync<T>(
            (IReadOnlyList<T> Items,
            string PlanHash,
            string KeyPrefix,
            Func<T, string> KeySelector,
            Func<T, CancellationToken, Task<ShopifyStoreWriteOutcome>> Write,
            IReadOnlySet<string> Completed,
            IShopifyStoreCheckpointStore CheckpointStore,
            OutcomeCounts Counts,
            CancellationToken CancellationToken,
            string TargetId,
            Func<T, ShopifyStoreWriteOutcome, Task>? OnOutcome,
            Func<T, Task>? OnResumed) parameters)
        {
            return ProcessStageAsync(
                parameters.Items,
                parameters.PlanHash,
                parameters.KeyPrefix,
                parameters.KeySelector,
                parameters.Write,
                parameters.Completed,
                parameters.CheckpointStore,
                parameters.Counts,
                parameters.CancellationToken,
                parameters.TargetId,
                parameters.OnOutcome,
                parameters.OnResumed);
        }

        private static async Task ProcessStageAsync<T>(
            IReadOnlyList<T> items,
            string planHash,
            string keyPrefix,
            Func<T, string> keySelector,
            Func<T, CancellationToken, Task<ShopifyStoreWriteOutcome>> write,
            IReadOnlySet<string> completed,
            IShopifyStoreCheckpointStore checkpointStore,
            OutcomeCounts counts,
            CancellationToken cancellationToken,
            string targetId,
            Func<T, ShopifyStoreWriteOutcome, Task>? onOutcome,
            Func<T, Task>? onResumed)
        {
            for (int index = 0; index < items.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                T item = items[index];
                string key = targetId + ":" + keyPrefix + ":" + keySelector(item);
                if (completed.Contains(key))
                {
                    counts.Resumed++;
                    if (onResumed != null)
                    {
                        await onResumed(item).ConfigureAwait(false);
                    }

                    continue;
                }

                ShopifyStoreWriteOutcome outcome = await write(item, cancellationToken).ConfigureAwait(false);
                CountOutcome(counts, outcome, key);
                if (onOutcome != null)
                {
                    await onOutcome(item, outcome).ConfigureAwait(false);
                }

                await checkpointStore.AppendCompletedKeyAsync(planHash, key, cancellationToken).ConfigureAwait(false);
            }
        }

        private static CsvRecord Row(int rowNumber, params string[] cells)
        {
            List<string> values = new List<string>(cells.Length);
            for (int index = 0; index < cells.Length; index++)
            {
                values.Add(cells[index]);
            }

            return new CsvRecord(rowNumber, rowNumber, values);
        }

        private static string ScoreText(double value)
        {
            return value.ToString("R", CultureInfo.InvariantCulture);
        }

        private static async Task<ShopifyStoreArtifacts> WriteArtifactsAsync(
            ShopifyStorePlan plan,
            ShopifyStoreRunReport report,
            string directory,
            CancellationToken cancellationToken)
        {
            Directory.CreateDirectory(directory);
            string summaryPath = Path.Combine(directory, "summary.csv");
            string rejectionsPath = Path.Combine(directory, "rejections.csv");
            string redirectsPath = Path.Combine(directory, "redirects.csv");
            string ordersPath = Path.Combine(directory, "imported-orders.csv");
            string itemsPath = Path.Combine(directory, "imported-order-items.csv");
            string reconciliationPath = Path.Combine(directory, "reconciliation.csv");
            string duplicatesPath = Path.Combine(directory, "duplicate-review.csv");
            await WriteTextAtomicAsync(summaryPath, report.SummaryCsv, cancellationToken).ConfigureAwait(false);
            await WriteTextAtomicAsync(rejectionsPath, CsvText(BuildRejectionRecords(plan), spreadsheetSafe: true), cancellationToken).ConfigureAwait(false);
            await WriteTextAtomicAsync(redirectsPath, CsvText(BuildRedirectRecords(plan)), cancellationToken).ConfigureAwait(false);
            await WriteTextAtomicAsync(ordersPath, CsvText(BuildOrderRecords(plan)), cancellationToken).ConfigureAwait(false);
            await WriteTextAtomicAsync(itemsPath, CsvText(BuildOrderItemRecords(plan)), cancellationToken).ConfigureAwait(false);
            await WriteTextAtomicAsync(reconciliationPath, CsvText(BuildReconciliationRecords(plan)), cancellationToken).ConfigureAwait(false);
            await WriteTextAtomicAsync(duplicatesPath, CsvText(BuildDuplicateRecords(plan), spreadsheetSafe: true), cancellationToken).ConfigureAwait(false);
            return new ShopifyStoreArtifacts(
                summaryPath,
                rejectionsPath,
                redirectsPath,
                ordersPath,
                itemsPath,
                reconciliationPath,
                duplicatesPath);
        }

        private static async Task WriteTextAtomicAsync(string path, string content, CancellationToken cancellationToken)
        {
            string? directory = Path.GetDirectoryName(path);
            if (string.IsNullOrEmpty(directory))
            {
                directory = ".";
            }

            string tempPath = Path.Combine(directory, ".etl-tmp-" + Guid.NewGuid().ToString("N") + ".txt");
            try
            {
                await File.WriteAllTextAsync(tempPath, content, new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);
                File.Move(tempPath, path, overwrite: true);
            }
            finally
            {
                if (File.Exists(tempPath))
                {
                    try
                    {
                        File.Delete(tempPath);
                    }
                    catch (IOException ex)
                    {
                        LogMessage.Error("The temporary artifact file '" + tempPath + "' could not be deleted.", ex, ("path", tempPath));
                    }
                    catch (UnauthorizedAccessException ex)
                    {
                        LogMessage.Error("The temporary artifact file '" + tempPath + "' could not be deleted.", ex, ("path", tempPath));
                    }
                }
            }
        }

        private sealed class OutcomeCounts
        {
            public int Created { get; set; }

            public int Resumed { get; set; }

            public int Unchanged { get; set; }

            public int Updated { get; set; }
        }
    }
}
