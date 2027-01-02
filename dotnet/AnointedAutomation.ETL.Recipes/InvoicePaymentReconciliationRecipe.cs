// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.ETL.Recipes
{
    /// <summary>
    /// Reconciles invoices with payments by invoice id, currency and an inclusive decimal tolerance, and reports
    /// matched pairs, unmatched rows and per-currency totals that balance.
    /// </summary>
    public sealed class InvoicePaymentReconciliationRecipe : IRecipe
    {
        private const string AmountColumn = "amount";
        private const string CurrencyColumn = "currency";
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
            RecipeSupport.RequireColumns(invoiceTable, "invoices", InvoiceIdColumn, CurrencyColumn, AmountColumn);
            RecipeSupport.RequireColumns(paymentTable, "payments", "paymentId", InvoiceIdColumn, CurrencyColumn, AmountColumn);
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
            ReadInvoices(invoiceTable, state);
            ReadPayments(paymentTable, state);
            state.Invoices.Sort(CompareInvoices);
            state.Payments.Sort(ComparePayments);
            MatchInvoices(state, context.Parameters.GetDecimal("tolerance"));
            ProcessUnmatchedPayments(state);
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

        private static void EnsureTotals(Dictionary<string, CurrencyTotals> totals, string currency)
        {
            if (!totals.ContainsKey(currency))
            {
                totals[currency] = new CurrencyTotals();
            }
        }

        private static PaymentRecord? FindBestPayment(
            List<PaymentRecord> payments,
            InvoiceRecord invoice,
            decimal tolerance,
            out int candidateCount,
            out decimal bestDifference)
        {
            PaymentRecord? best = null;
            candidateCount = 0;
            bestDifference = 0m;
            for (int paymentIndex = 0; paymentIndex < payments.Count; paymentIndex++)
            {
                PaymentRecord payment = payments[paymentIndex];
                if (!IsCandidate(payment, invoice, tolerance, out decimal difference))
                {
                    continue;
                }

                candidateCount++;
                if (IsBetterCandidate(payment, difference, best, bestDifference))
                {
                    best = payment;
                    bestDifference = difference;
                }
            }

            return best;
        }

        private static bool IsBetterCandidate(
            PaymentRecord payment,
            decimal difference,
            PaymentRecord? best,
            decimal bestDifference)
        {
            if (best == null)
            {
                return true;
            }

            decimal absoluteDifference = Math.Abs(difference);
            decimal absoluteBest = Math.Abs(bestDifference);
            if (absoluteDifference < absoluteBest)
            {
                return true;
            }

            return absoluteDifference == absoluteBest && string.CompareOrdinal(payment.PaymentId, best.PaymentId) < 0;
        }

        private static bool IsCandidate(
            PaymentRecord payment,
            InvoiceRecord invoice,
            decimal tolerance,
            out decimal difference)
        {
            difference = payment.Amount - invoice.Amount;
            if (payment.Matched || !string.Equals(payment.InvoiceId, invoice.InvoiceId, StringComparison.Ordinal)
                || !string.Equals(payment.Currency, invoice.Currency, StringComparison.Ordinal))
            {
                return false;
            }

            return Math.Abs(difference) <= tolerance;
        }

        private static bool IsCurrency(string currency)
        {
            if (currency.Length != 3)
            {
                return false;
            }

            for (int index = 0; index < currency.Length; index++)
            {
                char character = currency[index];
                if (character < 'A' || character > 'Z')
                {
                    return false;
                }
            }

            return true;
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
                [CurrencyColumn] = invoice.Currency,
                ["invoiceAmount"] = RecipeSupport.FormatMoney(invoice.Amount),
                ["paymentAmount"] = RecipeSupport.FormatMoney(payment.Amount),
                ["difference"] = RecipeSupport.FormatMoney(difference)
            };
            return RecipeSupport.CreateRow(output.Columns, values);
        }

        private static void MatchInvoices(ReconciliationState state, decimal tolerance)
        {
            for (int invoiceIndex = 0; invoiceIndex < state.Invoices.Count; invoiceIndex++)
            {
                InvoiceRecord invoice = state.Invoices[invoiceIndex];
                EnsureTotals(state.Totals, invoice.Currency);
                state.Totals[invoice.Currency].InvoiceTotal += invoice.Amount;
                PaymentRecord? best = FindBestPayment(state.Payments, invoice, tolerance, out int candidateCount, out decimal bestDifference);
                if (best == null)
                {
                    invoice.Reason = "no-matching-payment";
                    state.UnmatchedInvoiceRows.Add(UnmatchedInvoiceRow(
                        state.UnmatchedInvoiceOutput,
                        invoice.InvoiceId,
                        invoice.Currency,
                        RecipeSupport.FormatMoney(invoice.Amount),
                        invoice.Reason));
                    state.Totals[invoice.Currency].UnmatchedInvoiceTotal += invoice.Amount;
                    continue;
                }

                if (candidateCount > 1)
                {
                    state.AmbiguousMatches++;
                }

                invoice.Matched = true;
                best.Matched = true;
                state.Totals[invoice.Currency].MatchedInvoiceTotal += invoice.Amount;
                state.Totals[invoice.Currency].MatchedPaymentTotal += best.Amount;
                state.MatchedRows.Add(MatchedRow(state.MatchedOutput, invoice, best, bestDifference));
            }
        }

        private static void ProcessUnmatchedPayments(ReconciliationState state)
        {
            for (int paymentIndex = 0; paymentIndex < state.Payments.Count; paymentIndex++)
            {
                PaymentRecord payment = state.Payments[paymentIndex];
                EnsureTotals(state.Totals, payment.Currency);
                state.Totals[payment.Currency].PaymentTotal += payment.Amount;
                if (payment.Matched)
                {
                    continue;
                }

                string key = payment.InvoiceId + "\u001F" + payment.Currency;
                payment.Reason = state.FirstByKey.ContainsKey(key) ? "no-matching-invoice" : "invoice-not-found";
                state.UnmatchedPaymentRows.Add(UnmatchedPaymentRow(
                    state.UnmatchedPaymentOutput,
                    payment.PaymentId,
                    payment.InvoiceId,
                    payment.Currency,
                    RecipeSupport.FormatMoney(payment.Amount),
                    payment.Reason));
                state.Totals[payment.Currency].UnmatchedPaymentTotal += payment.Amount;
            }
        }

        private static void ReadInvoices(Table invoiceTable, ReconciliationState state)
        {
            for (int index = 0; index < invoiceTable.Count; index++)
            {
                IReadOnlyDictionary<string, string?> row = invoiceTable.Rows[index];
                string invoiceId = RecipeSupport.NormalizeKey(Table.Get(row, InvoiceIdColumn));
                string currency = RecipeSupport.NormalizeKey(Table.Get(row, CurrencyColumn));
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

        private static void ReadPayments(Table paymentTable, ReconciliationState state)
        {
            for (int index = 0; index < paymentTable.Count; index++)
            {
                IReadOnlyDictionary<string, string?> row = paymentTable.Rows[index];
                string paymentId = RecipeSupport.NormalizeKey(Table.Get(row, "paymentId"));
                string invoiceId = RecipeSupport.NormalizeKey(Table.Get(row, InvoiceIdColumn));
                string currency = RecipeSupport.NormalizeKey(Table.Get(row, CurrencyColumn));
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
                [CurrencyColumn] = currency,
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
                [CurrencyColumn] = currency,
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
                [CurrencyColumn] = currency,
                [AmountColumn] = amount,
                ["reason"] = reason
            };
            return RecipeSupport.CreateRow(output.Columns, values);
        }

        private static string? ValidateRow(string currency, string amountText, out decimal amount)
        {
            amount = 0m;
            if (!IsCurrency(currency))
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

            public string? Reason { get; set; }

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

            public string? Reason { get; set; }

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
