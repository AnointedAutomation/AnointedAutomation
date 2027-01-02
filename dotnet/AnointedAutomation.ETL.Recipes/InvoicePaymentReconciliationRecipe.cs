// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;

using AnointedAutomation.Reconciliation;

namespace AnointedAutomation.ETL.Recipes
{
    /// <summary>
    /// Reconciles invoices with payments by invoice id, currency and an inclusive decimal tolerance, and reports
    /// matched pairs, unmatched rows and per-currency totals that balance.
    /// </summary>
    public sealed class InvoicePaymentReconciliationRecipe : IRecipe
    {
        private const string AmountColumn = "amount";
        private const string InvoiceIdColumn = "invoiceId";

        private readonly RecipeSpec spec;

        /// <summary>
        /// Creates an invoice/payment reconciliation recipe.
        /// </summary>
        /// <param name="spec">The recipe spec.</param>
        public InvoicePaymentReconciliationRecipe(RecipeSpec spec)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            this.spec = spec;
        }

        /// <summary>
        /// Gets the spec this implementation serves.
        /// </summary>
        public RecipeSpec Spec => spec;

        /// <summary>
        /// Executes the recipe over the supplied inputs and parameters.
        /// </summary>
        /// <param name="context">The inputs, parameters and optional watermark.</param>
        /// <param name="cancellationToken">The caller cancellation token.</param>
        /// <returns>The output rows and counts.</returns>
        public Task<RecipeExecutionResult> ExecuteAsync(RecipeExecutionContext context, CancellationToken cancellationToken)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            cancellationToken.ThrowIfCancellationRequested();
            Table invoiceTable = RecipeSupport.RequireInput(context, "invoices");
            Table paymentTable = RecipeSupport.RequireInput(context, "payments");
            RecipeSupport.RequireColumns(invoiceTable, "invoices", InvoiceIdColumn, RecipeSupport.CurrencyColumn, AmountColumn);
            RecipeSupport.RequireColumns(paymentTable, "payments", "paymentId", InvoiceIdColumn, RecipeSupport.CurrencyColumn, AmountColumn);
            RecipeOutput matchedOutput = RecipeSupport.RequireOutput(context, "matched");
            RecipeOutput unmatchedInvoiceOutput = RecipeSupport.RequireOutput(context, "unmatchedInvoices");
            RecipeOutput unmatchedPaymentOutput = RecipeSupport.RequireOutput(context, "unmatchedPayments");
            RecipeOutput totalsOutput = RecipeSupport.RequireOutput(context, "totals");
            ReconciliationState state = new ReconciliationState(
                matchedOutput,
                unmatchedInvoiceOutput,
                unmatchedPaymentOutput,
                totalsOutput);
            state.TotalInvoices = invoiceTable.Count;
            state.TotalPayments = paymentTable.Count;
            ReadInvoices(invoiceTable, state, cancellationToken);
            ReadPayments(paymentTable, state, cancellationToken);
            state.Invoices.Sort(CompareInvoices);
            state.Payments.Sort(ComparePayments);
            MatchWithReconciler(state, context.Parameters.GetDecimal("tolerance"), cancellationToken);
            List<string> currencies = new List<string>(state.Totals.Keys);
            currencies.Sort(StringComparer.Ordinal);
            List<IReadOnlyDictionary<string, object?>> totalsRows = new List<IReadOnlyDictionary<string, object?>>();
            for (int index = 0; index < currencies.Count; index++)
            {
                string currency = currencies[index];
                totalsRows.Add(TotalsRow(totalsOutput, currency, state.Totals[currency]));
            }

            Dictionary<string, long> counts = new Dictionary<string, long>(StringComparer.Ordinal)
            {
                ["ambiguousMatches"] = state.AmbiguousMatches,
                ["conflicts"] = state.Conflicts,
                ["currencyCount"] = currencies.Count,
                ["invalidInvoices"] = state.InvalidInvoices,
                ["invalidPayments"] = state.InvalidPayments,
                ["matched"] = state.MatchedRows.Count,
                ["totalInvoices"] = state.TotalInvoices,
                ["totalPayments"] = state.TotalPayments,
                ["unmatchedInvoices"] = state.UnmatchedInvoiceRows.Count,
                ["unmatchedPayments"] = state.UnmatchedPaymentRows.Count
            };
            Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object?>>> outputs = new Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object?>>>(StringComparer.Ordinal)
            {
                [matchedOutput.Id] = state.MatchedRows,
                [unmatchedInvoiceOutput.Id] = state.UnmatchedInvoiceRows,
                [unmatchedPaymentOutput.Id] = state.UnmatchedPaymentRows,
                [totalsOutput.Id] = totalsRows
            };
            return Task.FromResult(new RecipeExecutionResult(outputs, counts, null));
        }

        private static void AccumulateTotals(ReconciliationState state)
        {
            foreach (InvoiceRecord invoice in state.Invoices)
            {
                EnsureTotals(state.Totals, invoice.Currency);
                state.Totals[invoice.Currency].InvoiceTotal += invoice.Amount;
                if (invoice.Matched)
                {
                    state.Totals[invoice.Currency].MatchedInvoiceTotal += invoice.Amount;
                }
                else
                {
                    state.Totals[invoice.Currency].UnmatchedInvoiceTotal += invoice.Amount;
                }
            }

            foreach (PaymentRecord payment in state.Payments)
            {
                EnsureTotals(state.Totals, payment.Currency);
                state.Totals[payment.Currency].PaymentTotal += payment.Amount;
                if (payment.Matched)
                {
                    state.Totals[payment.Currency].MatchedPaymentTotal += payment.Amount;
                }
                else
                {
                    state.Totals[payment.Currency].UnmatchedPaymentTotal += payment.Amount;
                }
            }
        }

        private static void AddMatchedRows(
            ReconciliationState state,
            ReconciliationResult result,
            Dictionary<string, InvoiceRecord> invoicesById,
            Dictionary<string, PaymentRecord> paymentsById)
        {
            foreach (MatchedPair pair in result.Matched)
            {
                InvoiceRecord invoice = invoicesById[pair.LeftId];
                PaymentRecord payment = paymentsById[pair.RightId];
                invoice.Matched = true;
                payment.Matched = true;
                state.MatchedRows.Add(MatchedRow(state.MatchedOutput, invoice, payment, pair.Difference));
            }
        }

        private static void AddUnmatchedInvoiceRows(
            ReconciliationState state,
            ReconciliationResult result,
            Dictionary<string, InvoiceRecord> invoicesById,
            HashSet<string> ambiguous,
            HashSet<string> conflicts)
        {
            List<InvoiceRecord> unmatchedInvoices = new List<InvoiceRecord>();
            foreach (string id in result.UnmatchedLeft)
            {
                unmatchedInvoices.Add(invoicesById[id]);
            }

            foreach (ReconConflict conflict in result.Conflicts)
            {
                foreach (string id in conflict.LeftIds)
                {
                    unmatchedInvoices.Add(invoicesById[id]);
                }
            }

            foreach (AmbiguousSet ambiguousSet in result.Ambiguous)
            {
                foreach (string id in ambiguousSet.LeftIds)
                {
                    unmatchedInvoices.Add(invoicesById[id]);
                }
            }

            unmatchedInvoices.Sort(CompareInvoices);
            foreach (InvoiceRecord invoice in unmatchedInvoices)
            {
                string reason = InvoiceUnmatchedReason(CompositeId(invoice.InvoiceId, invoice.Currency), ambiguous, conflicts);
                state.UnmatchedInvoiceRows.Add(UnmatchedInvoiceRow(
                    state.UnmatchedInvoiceOutput,
                    invoice.InvoiceId,
                    invoice.Currency,
                    RecipeSupport.FormatMoney(invoice.Amount),
                    reason));
            }
        }

        private static void AddUnmatchedPaymentRows(
            ReconciliationState state,
            ReconciliationResult result,
            Dictionary<string, PaymentRecord> paymentsById,
            HashSet<string> ambiguous,
            HashSet<string> conflicts)
        {
            List<PaymentRecord> unmatchedPayments = new List<PaymentRecord>();
            foreach (string id in result.UnmatchedRight)
            {
                unmatchedPayments.Add(paymentsById[id]);
            }

            foreach (ReconConflict conflict in result.Conflicts)
            {
                foreach (string id in conflict.RightIds)
                {
                    unmatchedPayments.Add(paymentsById[id]);
                }
            }

            foreach (AmbiguousSet ambiguousSet in result.Ambiguous)
            {
                foreach (string id in ambiguousSet.RightIds)
                {
                    unmatchedPayments.Add(paymentsById[id]);
                }
            }

            unmatchedPayments.Sort(ComparePayments);
            foreach (PaymentRecord payment in unmatchedPayments)
            {
                string reason = PaymentUnmatchedReason(CompositeId(payment.PaymentId, payment.Currency), ambiguous, conflicts, payment, state);
                state.UnmatchedPaymentRows.Add(UnmatchedPaymentRow(
                    state.UnmatchedPaymentOutput,
                    payment.PaymentId,
                    payment.InvoiceId,
                    payment.Currency,
                    RecipeSupport.FormatMoney(payment.Amount),
                    reason));
            }
        }

        private static void BuildReconciliationRecords(
            ReconciliationState state,
            Dictionary<string, InvoiceRecord> invoicesById,
            Dictionary<string, PaymentRecord> paymentsById,
            List<ReconRecord> left,
            List<ReconRecord> right)
        {
            foreach (InvoiceRecord invoice in state.Invoices)
            {
                string id = CompositeId(invoice.InvoiceId, invoice.Currency);
                invoicesById[id] = invoice;
                left.Add(new ReconRecord(
                    id,
                    new Dictionary<string, string>(StringComparer.Ordinal) { [InvoiceIdColumn] = invoice.InvoiceId },
                    invoice.Currency,
                    invoice.Amount));
            }

            foreach (PaymentRecord payment in state.Payments)
            {
                string id = CompositeId(payment.PaymentId, payment.Currency);
                paymentsById[id] = payment;
                right.Add(new ReconRecord(
                    id,
                    new Dictionary<string, string>(StringComparer.Ordinal) { [InvoiceIdColumn] = payment.InvoiceId },
                    payment.Currency,
                    payment.Amount));
            }
        }

        private static void CollectAmbiguousAndConflicts(
            ReconciliationResult result,
            HashSet<string> ambiguous,
            HashSet<string> conflicts)
        {
            foreach (AmbiguousSet ambiguousSet in result.Ambiguous)
            {
                foreach (string id in ambiguousSet.LeftIds)
                {
                    ambiguous.Add(id);
                }

                foreach (string id in ambiguousSet.RightIds)
                {
                    ambiguous.Add(id);
                }
            }

            foreach (ReconConflict conflict in result.Conflicts)
            {
                foreach (string id in conflict.LeftIds)
                {
                    conflicts.Add(id);
                }

                foreach (string id in conflict.RightIds)
                {
                    conflicts.Add(id);
                }
            }
        }

        private static int CompareInvoices(InvoiceRecord left, InvoiceRecord right)
        {
            int idComparison = string.CompareOrdinal(left.InvoiceId, right.InvoiceId);
            if (idComparison != 0)
            {
                return idComparison;
            }

            int currencyComparison = string.CompareOrdinal(left.Currency, right.Currency);
            if (currencyComparison != 0)
            {
                return currencyComparison;
            }

            return left.RowNumber.CompareTo(right.RowNumber);
        }

        private static int ComparePayments(PaymentRecord left, PaymentRecord right)
        {
            int idComparison = string.CompareOrdinal(left.PaymentId, right.PaymentId);
            if (idComparison != 0)
            {
                return idComparison;
            }

            return left.RowNumber.CompareTo(right.RowNumber);
        }

        private static string CompositeId(string id, string currency)
        {
            return id + "\u001F" + currency;
        }

        private static void EnsureTotals(Dictionary<string, CurrencyTotals> totals, string currency)
        {
            if (!totals.ContainsKey(currency))
            {
                totals[currency] = new CurrencyTotals();
            }
        }

        private static string InvoiceUnmatchedReason(string id, HashSet<string> ambiguous, HashSet<string> conflicts)
        {
            if (ambiguous.Contains(id))
            {
                return "ambiguous-match";
            }

            if (conflicts.Contains(id))
            {
                return "conflict";
            }

            return "no-matching-payment";
        }

        private static IReadOnlyDictionary<string, object?> MatchedRow(
            RecipeOutput output,
            InvoiceRecord invoice,
            PaymentRecord payment,
            decimal difference)
        {
            Dictionary<string, object?> values = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                [InvoiceIdColumn] = invoice.InvoiceId,
                ["paymentId"] = payment.PaymentId,
                [RecipeSupport.CurrencyColumn] = invoice.Currency,
                ["invoiceAmount"] = RecipeSupport.FormatMoney(invoice.Amount),
                ["paymentAmount"] = RecipeSupport.FormatMoney(payment.Amount),
                ["difference"] = RecipeSupport.FormatMoney(difference)
            };
            return RecipeSupport.CreateRow(output.Columns, values);
        }

        private static void MatchWithReconciler(
            ReconciliationState state,
            decimal tolerance,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            List<ReconRecord> left = new List<ReconRecord>(state.Invoices.Count);
            List<ReconRecord> right = new List<ReconRecord>(state.Payments.Count);
            Dictionary<string, InvoiceRecord> invoicesById = new Dictionary<string, InvoiceRecord>(StringComparer.Ordinal);
            Dictionary<string, PaymentRecord> paymentsById = new Dictionary<string, PaymentRecord>(StringComparer.Ordinal);
            BuildReconciliationRecords(state, invoicesById, paymentsById, left, right);
            ReconciliationResult result = Reconciler.Reconcile(
                left,
                right,
                new ReconciliationOptions(new List<string> { InvoiceIdColumn }, tolerance));
            cancellationToken.ThrowIfCancellationRequested();
            HashSet<string> ambiguous = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> conflicts = new HashSet<string>(StringComparer.Ordinal);
            CollectAmbiguousAndConflicts(result, ambiguous, conflicts);
            AddMatchedRows(state, result, invoicesById, paymentsById);
            AddUnmatchedInvoiceRows(state, result, invoicesById, ambiguous, conflicts);
            AddUnmatchedPaymentRows(state, result, paymentsById, ambiguous, conflicts);
            AccumulateTotals(state);
            state.AmbiguousMatches = result.Ambiguous.Count;
            state.Conflicts = result.Conflicts.Count;
        }

        private static string PaymentUnmatchedReason(
            string id,
            HashSet<string> ambiguous,
            HashSet<string> conflicts,
            PaymentRecord payment,
            ReconciliationState state)
        {
            if (ambiguous.Contains(id))
            {
                return "ambiguous-match";
            }

            if (conflicts.Contains(id))
            {
                return "conflict";
            }

            if (state.FirstByKey.ContainsKey(payment.InvoiceId + "\u001F" + payment.Currency))
            {
                return "no-matching-invoice";
            }

            return "invoice-not-found";
        }

        private static void ReadInvoices(Table invoiceTable, ReconciliationState state, CancellationToken cancellationToken)
        {
            for (int index = 0; index < invoiceTable.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                IReadOnlyDictionary<string, string?> row = invoiceTable.Rows[index];
                string invoiceId = RecipeSupport.NormalizeKey(Table.Get(row, InvoiceIdColumn));
                string currency = RecipeSupport.NormalizeKey(Table.Get(row, RecipeSupport.CurrencyColumn));
                string amountText = Trim(Table.Get(row, AmountColumn));
                decimal amount = 0m;
                string? reason;
                if (invoiceId.Length == 0)
                {
                    reason = "invalid-invoice-id";
                }
                else
                {
                    reason = ValidateRow(currency, amountText, out amount);
                }

                if (reason != null)
                {
                    state.InvalidInvoices++;
                    state.UnmatchedInvoiceRows.Add(UnmatchedInvoiceRow(state.UnmatchedInvoiceOutput, invoiceId, currency, amountText, reason));
                    continue;
                }

                string key = invoiceId + "\u001F" + currency;
                if (state.FirstByKey.ContainsKey(key))
                {
                    state.UnmatchedInvoiceRows.Add(UnmatchedInvoiceRow(state.UnmatchedInvoiceOutput, invoiceId, currency, amountText, "duplicate-invoice"));
                    EnsureTotals(state.Totals, currency);
                    state.Totals[currency].InvoiceTotal += amount;
                    state.Totals[currency].UnmatchedInvoiceTotal += amount;
                    continue;
                }

                InvoiceRecord record = new InvoiceRecord(invoiceId, currency, amount, index + 1);
                state.FirstByKey[key] = record;
                state.Invoices.Add(record);
            }
        }

        private static void ReadPayments(Table paymentTable, ReconciliationState state, CancellationToken cancellationToken)
        {
            for (int index = 0; index < paymentTable.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                IReadOnlyDictionary<string, string?> row = paymentTable.Rows[index];
                string paymentId = RecipeSupport.NormalizeKey(Table.Get(row, "paymentId"));
                string invoiceId = RecipeSupport.NormalizeKey(Table.Get(row, InvoiceIdColumn));
                string currency = RecipeSupport.NormalizeKey(Table.Get(row, RecipeSupport.CurrencyColumn));
                string amountText = Trim(Table.Get(row, AmountColumn));
                decimal amount = 0m;
                string? reason;
                if (paymentId.Length == 0)
                {
                    reason = "invalid-payment-id";
                }
                else
                {
                    reason = ValidateRow(currency, amountText, out amount);
                }

                if (reason != null)
                {
                    state.InvalidPayments++;
                    state.UnmatchedPaymentRows.Add(UnmatchedPaymentRow(state.UnmatchedPaymentOutput, paymentId, invoiceId, currency, amountText, reason));
                    continue;
                }

                if (state.SeenPayments.ContainsKey(paymentId))
                {
                    state.UnmatchedPaymentRows.Add(UnmatchedPaymentRow(state.UnmatchedPaymentOutput, paymentId, invoiceId, currency, amountText, "duplicate-payment"));
                    EnsureTotals(state.Totals, currency);
                    state.Totals[currency].PaymentTotal += amount;
                    state.Totals[currency].UnmatchedPaymentTotal += amount;
                    continue;
                }

                PaymentRecord record = new PaymentRecord(paymentId, invoiceId, currency, amount, index + 1);
                state.SeenPayments[paymentId] = record;
                state.Payments.Add(record);
            }
        }

        private static IReadOnlyDictionary<string, object?> TotalsRow(
            RecipeOutput output,
            string currency,
            CurrencyTotals totals)
        {
            Dictionary<string, object?> values = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                [RecipeSupport.CurrencyColumn] = currency,
                ["invoiceTotal"] = RecipeSupport.FormatMoney(totals.InvoiceTotal),
                ["paymentTotal"] = RecipeSupport.FormatMoney(totals.PaymentTotal),
                ["matchedInvoiceTotal"] = RecipeSupport.FormatMoney(totals.MatchedInvoiceTotal),
                ["matchedPaymentTotal"] = RecipeSupport.FormatMoney(totals.MatchedPaymentTotal),
                ["unmatchedInvoiceTotal"] = RecipeSupport.FormatMoney(totals.UnmatchedInvoiceTotal),
                ["unmatchedPaymentTotal"] = RecipeSupport.FormatMoney(totals.UnmatchedPaymentTotal)
            };
            return RecipeSupport.CreateRow(output.Columns, values);
        }

        private static string Trim(string? value)
        {
            if (value == null)
            {
                return string.Empty;
            }

            return value.Trim();
        }

        private static IReadOnlyDictionary<string, object?> UnmatchedInvoiceRow(
            RecipeOutput output,
            string invoiceId,
            string currency,
            string amount,
            string reason)
        {
            Dictionary<string, object?> values = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                [InvoiceIdColumn] = invoiceId,
                [RecipeSupport.CurrencyColumn] = currency,
                [AmountColumn] = amount,
                ["reason"] = reason
            };
            return RecipeSupport.CreateRow(output.Columns, values);
        }

        private static IReadOnlyDictionary<string, object?> UnmatchedPaymentRow(
            RecipeOutput output,
            string paymentId,
            string invoiceId,
            string currency,
            string amount,
            string reason)
        {
            Dictionary<string, object?> values = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["paymentId"] = paymentId,
                [InvoiceIdColumn] = invoiceId,
                [RecipeSupport.CurrencyColumn] = currency,
                [AmountColumn] = amount,
                ["reason"] = reason
            };
            return RecipeSupport.CreateRow(output.Columns, values);
        }

        private static string? ValidateRow(string currency, string amountText, out decimal amount)
        {
            amount = 0m;
            if (!RecipeSupport.IsCurrency(currency))
            {
                return "invalid-currency";
            }

            if (!decimal.TryParse(amountText, NumberStyles.Number, CultureInfo.InvariantCulture, out amount))
            {
                return "invalid-amount";
            }

            return null;
        }

        private sealed class CurrencyTotals
        {
            public decimal InvoiceTotal { get; set; }

            public decimal MatchedInvoiceTotal { get; set; }

            public decimal MatchedPaymentTotal { get; set; }

            public decimal PaymentTotal { get; set; }

            public decimal UnmatchedInvoiceTotal { get; set; }

            public decimal UnmatchedPaymentTotal { get; set; }
        }

        private sealed class InvoiceRecord
        {
            public InvoiceRecord(string invoiceId, string currency, decimal amount, int rowNumber)
            {
                InvoiceId = invoiceId;
                Currency = currency;
                Amount = amount;
                RowNumber = rowNumber;
            }

            public decimal Amount { get; }

            public string Currency { get; }

            public string InvoiceId { get; }

            public bool Matched { get; set; }


            public int RowNumber { get; }
        }

        private sealed class PaymentRecord
        {
            public PaymentRecord(string paymentId, string invoiceId, string currency, decimal amount, int rowNumber)
            {
                PaymentId = paymentId;
                InvoiceId = invoiceId;
                Currency = currency;
                Amount = amount;
                RowNumber = rowNumber;
            }

            public decimal Amount { get; }

            public string Currency { get; }

            public string InvoiceId { get; }

            public bool Matched { get; set; }

            public string PaymentId { get; }


            public int RowNumber { get; }
        }

        private sealed class ReconciliationState
        {
            public ReconciliationState(
                RecipeOutput matchedOutput,
                RecipeOutput unmatchedInvoiceOutput,
                RecipeOutput unmatchedPaymentOutput,
                RecipeOutput totalsOutput)
            {
                MatchedOutput = matchedOutput;
                UnmatchedInvoiceOutput = unmatchedInvoiceOutput;
                UnmatchedPaymentOutput = unmatchedPaymentOutput;
                TotalsOutput = totalsOutput;
            }

            public long AmbiguousMatches { get; set; }

            public long Conflicts { get; set; }

            public Dictionary<string, InvoiceRecord> FirstByKey { get; } = new Dictionary<string, InvoiceRecord>(StringComparer.Ordinal);

            public long InvalidInvoices { get; set; }

            public long InvalidPayments { get; set; }

            public List<InvoiceRecord> Invoices { get; } = new List<InvoiceRecord>();

            public RecipeOutput MatchedOutput { get; }

            public List<IReadOnlyDictionary<string, object?>> MatchedRows { get; } = new List<IReadOnlyDictionary<string, object?>>();

            public List<PaymentRecord> Payments { get; } = new List<PaymentRecord>();

            public Dictionary<string, PaymentRecord> SeenPayments { get; } = new Dictionary<string, PaymentRecord>(StringComparer.Ordinal);

            public long TotalInvoices { get; set; }

            public long TotalPayments { get; set; }

            public Dictionary<string, CurrencyTotals> Totals { get; } = new Dictionary<string, CurrencyTotals>(StringComparer.Ordinal);

            public RecipeOutput TotalsOutput { get; }

            public RecipeOutput UnmatchedInvoiceOutput { get; }

            public List<IReadOnlyDictionary<string, object?>> UnmatchedInvoiceRows { get; } = new List<IReadOnlyDictionary<string, object?>>();

            public RecipeOutput UnmatchedPaymentOutput { get; }

            public List<IReadOnlyDictionary<string, object?>> UnmatchedPaymentRows { get; } = new List<IReadOnlyDictionary<string, object?>>();
        }
    }
}
