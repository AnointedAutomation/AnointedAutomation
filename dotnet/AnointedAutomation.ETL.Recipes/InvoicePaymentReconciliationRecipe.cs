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
            RecipeSupport.RequireColumns(invoiceTable, "invoices", "invoiceId", "currency", "amount");
            RecipeSupport.RequireColumns(paymentTable, "payments", "paymentId", "invoiceId", "currency", "amount");
            RecipeOutput matchedOutput = RecipeSupport.RequireOutput(context, "matched");
            RecipeOutput unmatchedInvoiceOutput = RecipeSupport.RequireOutput(context, "unmatchedInvoices");
            RecipeOutput unmatchedPaymentOutput = RecipeSupport.RequireOutput(context, "unmatchedPayments");
            RecipeOutput totalsOutput = RecipeSupport.RequireOutput(context, "totals");
            decimal tolerance = context.Parameters.GetDecimal("tolerance");

            List<IReadOnlyDictionary<string, object?>> unmatchedInvoiceRows = new List<IReadOnlyDictionary<string, object?>>();
            List<IReadOnlyDictionary<string, object?>> unmatchedPaymentRows = new List<IReadOnlyDictionary<string, object?>>();
            List<InvoiceRecord> invoices = new List<InvoiceRecord>();
            List<PaymentRecord> payments = new List<PaymentRecord>();
            Dictionary<string, CurrencyTotals> totals = new Dictionary<string, CurrencyTotals>(StringComparer.Ordinal);
            long invalidInvoices = 0;
            long invalidPayments = 0;
            long totalInvoices = invoiceTable.Count;
            long totalPayments = paymentTable.Count;
            Dictionary<string, InvoiceRecord> firstByKey = new Dictionary<string, InvoiceRecord>(StringComparer.Ordinal);

            for (int index = 0; index < invoiceTable.Count; index++)
            {
                IReadOnlyDictionary<string, string?> row = invoiceTable.Rows[index];
                string invoiceId = RecipeSupport.NormalizeKey(Table.Get(row, "invoiceId"));
                string currency = RecipeSupport.NormalizeKey(Table.Get(row, "currency"));
                string amountText = Trim(Table.Get(row, "amount"));
                if (invoiceId.Length == 0)
                {
                    invalidInvoices++;
                    unmatchedInvoiceRows.Add(UnmatchedInvoiceRow(unmatchedInvoiceOutput, invoiceId, currency, amountText, "invalid-invoice-id"));
                    continue;
                }

                if (!IsCurrency(currency))
                {
                    invalidInvoices++;
                    unmatchedInvoiceRows.Add(UnmatchedInvoiceRow(unmatchedInvoiceOutput, invoiceId, currency, amountText, "invalid-currency"));
                    continue;
                }

                if (!decimal.TryParse(amountText, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal amount))
                {
                    invalidInvoices++;
                    unmatchedInvoiceRows.Add(UnmatchedInvoiceRow(unmatchedInvoiceOutput, invoiceId, currency, amountText, "invalid-amount"));
                    continue;
                }

                string key = invoiceId + "\u001F" + currency;
                if (firstByKey.ContainsKey(key))
                {
                    unmatchedInvoiceRows.Add(UnmatchedInvoiceRow(unmatchedInvoiceOutput, invoiceId, currency, amountText, "duplicate-invoice"));
                    EnsureTotals(totals, currency);
                    totals[currency].InvoiceTotal += amount;
                    totals[currency].UnmatchedInvoiceTotal += amount;
                    continue;
                }

                InvoiceRecord record = new InvoiceRecord(invoiceId, currency, amount, index + 1);
                firstByKey[key] = record;
                invoices.Add(record);
            }

            Dictionary<string, PaymentRecord> seenPayments = new Dictionary<string, PaymentRecord>(StringComparer.Ordinal);
            for (int index = 0; index < paymentTable.Count; index++)
            {
                IReadOnlyDictionary<string, string?> row = paymentTable.Rows[index];
                string paymentId = RecipeSupport.NormalizeKey(Table.Get(row, "paymentId"));
                string invoiceId = RecipeSupport.NormalizeKey(Table.Get(row, "invoiceId"));
                string currency = RecipeSupport.NormalizeKey(Table.Get(row, "currency"));
                string amountText = Trim(Table.Get(row, "amount"));
                if (paymentId.Length == 0)
                {
                    invalidPayments++;
                    unmatchedPaymentRows.Add(UnmatchedPaymentRow(unmatchedPaymentOutput, paymentId, invoiceId, currency, amountText, "invalid-payment-id"));
                    continue;
                }

                if (!IsCurrency(currency))
                {
                    invalidPayments++;
                    unmatchedPaymentRows.Add(UnmatchedPaymentRow(unmatchedPaymentOutput, paymentId, invoiceId, currency, amountText, "invalid-currency"));
                    continue;
                }

                if (!decimal.TryParse(amountText, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal amount))
                {
                    invalidPayments++;
                    unmatchedPaymentRows.Add(UnmatchedPaymentRow(unmatchedPaymentOutput, paymentId, invoiceId, currency, amountText, "invalid-amount"));
                    continue;
                }

                if (seenPayments.ContainsKey(paymentId))
                {
                    unmatchedPaymentRows.Add(UnmatchedPaymentRow(unmatchedPaymentOutput, paymentId, invoiceId, currency, amountText, "duplicate-payment"));
                    EnsureTotals(totals, currency);
                    totals[currency].PaymentTotal += amount;
                    totals[currency].UnmatchedPaymentTotal += amount;
                    continue;
                }

                PaymentRecord record = new PaymentRecord(paymentId, invoiceId, currency, amount, index + 1);
                seenPayments[paymentId] = record;
                payments.Add(record);
            }

            invoices.Sort(CompareInvoices);
            payments.Sort(ComparePayments);
            List<IReadOnlyDictionary<string, object?>> matchedRows = new List<IReadOnlyDictionary<string, object?>>();
            long ambiguousMatches = 0;
            for (int invoiceIndex = 0; invoiceIndex < invoices.Count; invoiceIndex++)
            {
                InvoiceRecord invoice = invoices[invoiceIndex];
                EnsureTotals(totals, invoice.Currency);
                totals[invoice.Currency].InvoiceTotal += invoice.Amount;
                PaymentRecord? best = null;
                int candidateCount = 0;
                decimal bestDifference = 0m;
                for (int paymentIndex = 0; paymentIndex < payments.Count; paymentIndex++)
                {
                    PaymentRecord payment = payments[paymentIndex];
                    if (payment.Matched || !string.Equals(payment.InvoiceId, invoice.InvoiceId, StringComparison.Ordinal)
                        || !string.Equals(payment.Currency, invoice.Currency, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    decimal difference = payment.Amount - invoice.Amount;
                    if (Math.Abs(difference) > tolerance)
                    {
                        continue;
                    }

                    candidateCount++;
                    if (best == null || Math.Abs(difference) < Math.Abs(bestDifference)
                        || (Math.Abs(difference) == Math.Abs(bestDifference) && string.CompareOrdinal(payment.PaymentId, best.PaymentId) < 0))
                    {
                        best = payment;
                        bestDifference = difference;
                    }
                }

                if (best == null)
                {
                    invoice.Reason = "no-matching-payment";
                    unmatchedInvoiceRows.Add(UnmatchedInvoiceRow(unmatchedInvoiceOutput, invoice.InvoiceId, invoice.Currency, RecipeSupport.FormatMoney(invoice.Amount), invoice.Reason));
                    totals[invoice.Currency].UnmatchedInvoiceTotal += invoice.Amount;
                    continue;
                }

                if (candidateCount > 1)
                {
                    ambiguousMatches++;
                }

                invoice.Matched = true;
                best.Matched = true;
                EnsureTotals(totals, invoice.Currency);
                totals[invoice.Currency].MatchedInvoiceTotal += invoice.Amount;
                totals[invoice.Currency].MatchedPaymentTotal += best.Amount;
                matchedRows.Add(MatchedRow(matchedOutput, invoice, best, bestDifference));
            }

            for (int paymentIndex = 0; paymentIndex < payments.Count; paymentIndex++)
            {
                PaymentRecord payment = payments[paymentIndex];
                EnsureTotals(totals, payment.Currency);
                totals[payment.Currency].PaymentTotal += payment.Amount;
                if (payment.Matched)
                {
                    continue;
                }

                string key = payment.InvoiceId + "\u001F" + payment.Currency;
                payment.Reason = firstByKey.ContainsKey(key) ? "no-matching-invoice" : "invoice-not-found";
                unmatchedPaymentRows.Add(UnmatchedPaymentRow(unmatchedPaymentOutput, payment.PaymentId, payment.InvoiceId, payment.Currency, RecipeSupport.FormatMoney(payment.Amount), payment.Reason));
                totals[payment.Currency].UnmatchedPaymentTotal += payment.Amount;
            }

            List<IReadOnlyDictionary<string, object?>> totalsRows = new List<IReadOnlyDictionary<string, object?>>();
            List<string> currencies = new List<string>(totals.Keys);
            currencies.Sort(StringComparer.Ordinal);
            for (int index = 0; index < currencies.Count; index++)
            {
                string currency = currencies[index];
                totalsRows.Add(TotalsRow(totalsOutput, currency, totals[currency]));
            }

            Dictionary<string, long> counts = new Dictionary<string, long>(StringComparer.Ordinal)
            {
                ["ambiguousMatches"] = ambiguousMatches,
                ["currencyCount"] = currencies.Count,
                ["invalidInvoices"] = invalidInvoices,
                ["invalidPayments"] = invalidPayments,
                ["matched"] = matchedRows.Count,
                ["totalInvoices"] = totalInvoices,
                ["totalPayments"] = totalPayments,
                ["unmatchedInvoices"] = unmatchedInvoiceRows.Count,
                ["unmatchedPayments"] = unmatchedPaymentRows.Count
            };
            Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object?>>> outputs = new Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object?>>>(StringComparer.Ordinal)
            {
                [matchedOutput.Id] = matchedRows,
                [unmatchedInvoiceOutput.Id] = unmatchedInvoiceRows,
                [unmatchedPaymentOutput.Id] = unmatchedPaymentRows,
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
                ["invoiceId"] = invoice.InvoiceId,
                ["paymentId"] = payment.PaymentId,
                ["currency"] = invoice.Currency,
                ["invoiceAmount"] = RecipeSupport.FormatMoney(invoice.Amount),
                ["paymentAmount"] = RecipeSupport.FormatMoney(payment.Amount),
                ["difference"] = RecipeSupport.FormatMoney(difference)
            };
            return RecipeSupport.CreateRow(output.Columns, values);
        }

        private static IReadOnlyDictionary<string, object?> TotalsRow(
            RecipeOutput output,
            string currency,
            CurrencyTotals totals)
        {
            Dictionary<string, object?> values = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["currency"] = currency,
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
                ["invoiceId"] = invoiceId,
                ["currency"] = currency,
                ["amount"] = amount,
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
                ["invoiceId"] = invoiceId,
                ["currency"] = currency,
                ["amount"] = amount,
                ["reason"] = reason
            };
            return RecipeSupport.CreateRow(output.Columns, values);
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
    }
}
