// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using AnointedAutomation.GrantKit.Templates;

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>
    /// What one transform did with one program data value. A caller tells a value with nothing to transform apart
    /// from a value of the wrong shape, so a required field can report <c>missing-required</c> for the first and
    /// <c>type-mismatch</c> for the second.
    /// </summary>
    internal enum TransformOutcome
    {
        /// <summary>Not determined; no run has this outcome.</summary>
        None = 0,

        /// <summary>The transform wrote text.</summary>
        Wrote = 1,

        /// <summary>There is no value to transform, for example a sum over an empty sequence.</summary>
        NoValue = 2,

        /// <summary>The value has the wrong shape for this transform.</summary>
        TypeMismatch = 3,
    }

    /// <summary>
    /// The names a template field transform can use, and what each one writes. A loader rejects any other name, so a
    /// typo fails before a report is written. Every transform writes invariant text, so the same data gives the same
    /// bytes on every machine.
    /// </summary>
    public static class TransformRegistry
    {
        private static readonly string[] Names =
        {
            "sum",
            "count",
            "average",
            "percent",
            "join",
            "date-format",
            "round",
            "currency",
        };

        /// <summary>Tells whether a transform name is one the kit knows.</summary>
        /// <param name="name">The transform name, for example <c>sum</c>. Not null.</param>
        /// <returns>True when the name is known. The check is ordinal and case sensitive.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="name"/> is null.</exception>
        public static bool IsKnown(string name)
        {
            if (name == null)
            {
                throw new ArgumentNullException(nameof(name));
            }
            for (int i = 0; i < Names.Length; i++)
            {
                if (string.Equals(Names[i], name, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Writes one program data value through one transform. A value of the wrong shape is reported as false, so
        /// the caller can add a <see cref="FindingCodes.TypeMismatch"/> finding.
        /// </summary>
        /// <param name="transform">The transform name. Not null, and one <see cref="IsKnown"/> accepts.</param>
        /// <param name="value">The program data value. Not null.</param>
        /// <param name="text">The transformed text, or null when the value has the wrong shape.</param>
        /// <returns>True when the transform wrote a text.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="transform"/> or <paramref name="value"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="transform"/> is not a known name.</exception>
        internal static bool TryApply(string transform, TemplateNode value, out string? text)
        {
            if (transform == null)
            {
                throw new ArgumentNullException(nameof(transform));
            }
            if (value == null)
            {
                throw new ArgumentNullException(nameof(value));
            }

            if (string.Equals(transform, "sum", StringComparison.Ordinal))
            {
                return TrySum(value, out text);
            }
            if (string.Equals(transform, "count", StringComparison.Ordinal))
            {
                return TryCount(value, out text);
            }
            if (string.Equals(transform, "average", StringComparison.Ordinal))
            {
                return TryAverage(value, out text);
            }
            if (string.Equals(transform, "percent", StringComparison.Ordinal))
            {
                return TryPercent(value, out text);
            }
            if (string.Equals(transform, "join", StringComparison.Ordinal))
            {
                return TryJoin(value, out text);
            }
            if (string.Equals(transform, "date-format", StringComparison.Ordinal))
            {
                return TryDateFormat(value, out text);
            }
            if (string.Equals(transform, "round", StringComparison.Ordinal))
            {
                return TryRound(value, out text);
            }
            if (string.Equals(transform, "currency", StringComparison.Ordinal))
            {
                return TryCurrency(value, out text);
            }

            throw new ArgumentException("Transform '" + transform + "' is not one the kit knows.", nameof(transform));
        }

        /// <summary>
        /// Runs one transform and says why it wrote no text: an empty value has nothing to transform, while a value of
        /// the wrong shape cannot be transformed at all.
        /// </summary>
        /// <param name="transform">The transform name. Not null, and one <see cref="IsKnown"/> accepts.</param>
        /// <param name="value">The program data value. Not null.</param>
        /// <param name="text">The transformed text, or null when the transform wrote none.</param>
        /// <returns>Whether the transform wrote text, had no value, or met a value of the wrong shape.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="transform"/> or <paramref name="value"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="transform"/> is not a known name.</exception>
        internal static TransformOutcome Apply(string transform, TemplateNode value, out string? text)
        {
            if (TryApply(transform, value, out text) && text != null && !string.IsNullOrWhiteSpace(text))
            {
                return TransformOutcome.Wrote;
            }

            text = null;
            if (IsEmptyValue(value))
            {
                return TransformOutcome.NoValue;
            }

            return TransformOutcome.TypeMismatch;
        }

        private static bool IsEmptyValue(TemplateNode value)
        {
            if (value.kind == TemplateNodeKind.Sequence && value.Items.Count == 0)
            {
                return true;
            }

            return value.kind == TemplateNodeKind.Scalar && value.Scalar == null;
        }

        private static bool TrySum(TemplateNode value, out string? text)
        {
            text = null;
            if (value.kind != TemplateNodeKind.Sequence || value.Items.Count == 0)
            {
                return false;
            }

            decimal total = 0m;
            for (int i = 0; i < value.Items.Count; i++)
            {
                decimal number;
                if (!TryNumber(value.Items[i], out number))
                {
                    return false;
                }
                if (!TryAdd(total, number, out total))
                {
                    return false;
                }
            }

            text = FormatNumber(total);
            return true;
        }

        private static bool TryCount(TemplateNode value, out string? text)
        {
            text = null;
            if (value.kind != TemplateNodeKind.Sequence)
            {
                return false;
            }

            text = value.Items.Count.ToString(CultureInfo.InvariantCulture);
            return true;
        }

        private static bool TryAverage(TemplateNode value, out string? text)
        {
            text = null;
            if (value.kind != TemplateNodeKind.Sequence || value.Items.Count == 0)
            {
                return false;
            }

            decimal total = 0m;
            for (int i = 0; i < value.Items.Count; i++)
            {
                decimal number;
                if (!TryNumber(value.Items[i], out number))
                {
                    return false;
                }
                if (!TryAdd(total, number, out total))
                {
                    return false;
                }
            }

            text = FormatRounded(total / value.Items.Count, 2);
            return true;
        }

        private static bool TryPercent(TemplateNode value, out string? text)
        {
            text = null;
            decimal number;
            if (!TryNumber(value, out number))
            {
                return false;
            }

            // A percent past the decimal range is a finding too, never a throw.
            if (Math.Abs(number) > decimal.MaxValue / 100m)
            {
                return false;
            }

            text = FormatRounded(number * 100m, 2) + "%";
            return true;
        }

        private static bool TryJoin(TemplateNode value, out string? text)
        {
            text = null;
            if (value.kind != TemplateNodeKind.Sequence)
            {
                return false;
            }

            List<string> items = new List<string>(value.Items.Count);
            for (int i = 0; i < value.Items.Count; i++)
            {
                TemplateNode item = value.Items[i];
                if (item.kind != TemplateNodeKind.Scalar || item.Scalar == null)
                {
                    return false;
                }
                items.Add(item.Scalar);
            }

            text = string.Join(", ", items);
            return true;
        }

        private static bool TryDateFormat(TemplateNode value, out string? text)
        {
            text = null;
            if (value.kind != TemplateNodeKind.Scalar || value.Scalar == null)
            {
                return false;
            }

            // The day a funder report needs is the day as written, so a date with an offset keeps its own clock time
            // and is never moved to the UTC day.
            DateTimeOffset parsed;
            bool ok = DateTimeOffset.TryParse(
                value.Scalar,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal,
                out parsed);
            if (!ok)
            {
                return false;
            }

            text = parsed.DateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            return true;
        }

        private static bool TryRound(TemplateNode value, out string? text)
        {
            text = null;
            decimal number;
            if (!TryNumber(value, out number))
            {
                return false;
            }

            text = FormatRounded(number, 0);
            return true;
        }

        private static bool TryCurrency(TemplateNode value, out string? text)
        {
            text = null;
            decimal number;
            if (!TryNumber(value, out number))
            {
                return false;
            }

            decimal rounded = decimal.Round(number, 2, MidpointRounding.AwayFromZero);
            text = rounded.ToString("#,##0.00", CultureInfo.InvariantCulture);
            return true;
        }

        private static bool TryNumber(TemplateNode node, out decimal number)
        {
            number = 0m;
            if (node.kind != TemplateNodeKind.Scalar || node.Scalar == null)
            {
                return false;
            }

            // JSON exponent notation, for example 1.5e3, is a number a template can use too.
            const NumberStyles styles = NumberStyles.Float | NumberStyles.AllowThousands;
            return decimal.TryParse(node.Scalar, styles, CultureInfo.InvariantCulture, out number);
        }

        private static bool TryAdd(decimal total, decimal number, out decimal sum)
        {
            sum = total;
            if (number > 0m && total > decimal.MaxValue - number)
            {
                return false;
            }
            if (number < 0m && total < decimal.MinValue - number)
            {
                return false;
            }

            sum = total + number;
            return true;
        }

        private static string FormatNumber(decimal value)
        {
            return value.ToString("0.############################", CultureInfo.InvariantCulture);
        }

        private static string FormatRounded(decimal value, int decimals)
        {
            decimal rounded = decimal.Round(value, decimals, MidpointRounding.AwayFromZero);
            if (decimals == 0)
            {
                return rounded.ToString("0", CultureInfo.InvariantCulture);
            }

            string pattern = "0." + new string('#', decimals);
            return rounded.ToString(pattern, CultureInfo.InvariantCulture);
        }
    }
}
