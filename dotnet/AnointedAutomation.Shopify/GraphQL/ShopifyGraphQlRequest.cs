// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//
// One GraphQL document plus its variables. Knows whether it is a mutation and whether that mutation carries an
// @idempotent key, which is what the retry policy needs to decide if a resend is safe.

using System;
using System.Collections.Generic;
using System.Text.Json;

namespace AnointedAutomation.Shopify.GraphQL
{
    /// <summary>A Shopify Admin GraphQL request.</summary>
    public sealed class ShopifyGraphQlRequest
    {
        private readonly TimeSpan? _maxPreSendWait;

        /// <summary>Create a request. <paramref name="variables"/> may be null (no variables).</summary>
        public ShopifyGraphQlRequest(string query, IReadOnlyDictionary<string, object?>? variables)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                throw new ArgumentException("A GraphQL query is required.", nameof(query));
            }
            Query = query;
            Variables = variables;
            OperationName = ShopifyGraphQlErrors.OperationName(query);
            IsMutation = MayBeMutation(query);
            IsIdempotent = IsMutation && ShopifyIdempotency.UsesDirective(query) && HasKey(variables);
        }

        /// <summary>True for a mutation that uses @idempotent AND passes a non-empty key variable: only such a mutation
        /// is resent after a 5xx or a network failure.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public bool IsIdempotent { get; }

        /// <summary>True for a mutation document.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public bool IsMutation { get; }

        /// <summary>The longest wait on the cost bucket this call accepts before each send. When the bucket needs longer the
        /// call is not sent and ends as <see cref="ShopifyCallOutcome.NotSent"/> with the time to try again. Null: no budget,
        /// the call waits up to <see cref="ShopifyGraphQlClientOptions.MaxPreThrottleWait"/>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public TimeSpan? MaxPreSendWait
        {
            get => _maxPreSendWait;
            init
            {
                if (value.HasValue && value.Value < TimeSpan.Zero)
                {
                    throw new ArgumentOutOfRangeException(nameof(value), value, "A wait budget is zero or more.");
                }
                _maxPreSendWait = value;
            }
        }

        /// <summary>The operation name ("mutation RefundCreate" = RefundCreate), else the first field.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public string OperationName { get; }

        /// <summary>Who the call is for; selects how the cost bucket paces it (see <see cref="ShopifyBucketPriority"/>).
        /// Background unless set.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public ShopifyBucketPriority Priority { get; init; } = ShopifyBucketPriority.Background;

        /// <summary>The GraphQL document.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string Query { get; }

        /// <summary>True when a resend after an unknown outcome (5xx, network failure) cannot apply twice.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public bool SafeToResendAfterUnknownOutcome => !IsMutation || IsIdempotent;

        /// <summary>The variables, or null.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public IReadOnlyDictionary<string, object?>? Variables { get; }

        /// <summary>
        /// True when any executable operation in <paramref name="query"/> is a mutation, or when the operation type
        /// cannot be determined (fail closed: such a request is never resent after an unknown outcome). Comments,
        /// string literals (including block strings) and fragment definitions are skipped; a shorthand
        /// <c>{ ... }</c> document is a query.
        /// </summary>
        public static bool MayBeMutation(string query)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                return true;
            }
            int depth = 0;
            bool sawOperation = false;
            bool inHeader = false; // between a definition keyword and its selection set: names, variables, directives
            int i = 0;
            while (i < query.Length)
            {
                if (!Advance(query, ref i, ref depth, ref inHeader, ref sawOperation))
                {
                    return true;
                }
            }
            return depth != 0 || inHeader || !sawOperation;
        }

        /// <summary>The JSON body POSTed to graphql.json.</summary>
        public string ToJson()
        {
            Dictionary<string, object?> body = new Dictionary<string, object?> { ["query"] = Query };
            if (Variables != null)
            {
                body["variables"] = Variables;
            }
            return JsonSerializer.Serialize(body);
        }

        private static bool Advance(string query, ref int i, ref int depth, ref bool inHeader, ref bool sawOperation)
        {
            char c = query[i];
            if (c == '#')
            {
                i = SkipComment(query, i);
            }
            else if (c == '"')
            {
                i = SkipLiteral(query, i);
            }
            else if (c == '{')
            {
                if (depth == 0)
                {
                    sawOperation |= !inHeader;
                    inHeader = false;
                }
                depth++;
                i++;
            }
            else if (c == '}')
            {
                depth--;
                i++;
            }
            else if (depth == 0)
            {
                return AdvanceHeader(query, ref i, ref inHeader, ref sawOperation);
            }
            else
            {
                i++;
            }
            return i >= 0 && depth >= 0;
        }

        private static bool AdvanceHeader(string query, ref int i, ref bool inHeader, ref bool sawOperation)
        {
            char c = query[i];
            if (c == '(')
            {
                int close = SkipParens(query, i);
                i = close + 1;
                return close >= 0;
            }
            if (!char.IsLetter(c) && c != '_')
            {
                i++;
                return true;
            }
            string word = ReadWord(query, ref i);
            if (inHeader)
            {
                return true;
            }
            inHeader = true;
            if (string.Equals(word, "fragment", StringComparison.Ordinal))
            {
                return true;
            }
            if (!string.Equals(word, "query", StringComparison.Ordinal) && !string.Equals(word, "subscription", StringComparison.Ordinal))
            {
                return false; // Mutations and unknown top-level definitions cannot be retried as reads.
            }
            sawOperation = true;
            return true;
        }

        private static bool HasKey(IReadOnlyDictionary<string, object?>? variables)
        {
            if (variables == null || !variables.TryGetValue(ShopifyIdempotency.KeyVariable, out object? key) || key == null)
            {
                return false;
            }
            return !string.IsNullOrWhiteSpace(key.ToString());
        }

        private static string ReadWord(string query, ref int i)
        {
            int start = i;
            while (i < query.Length && (char.IsLetterOrDigit(query[i]) || query[i] == '_'))
            {
                i++;
            }
            return query.Substring(start, i - start);
        }

        private static int SkipComment(string query, int i)
        {
            while (i < query.Length && query[i] != '\n' && query[i] != '\r')
            {
                i++;
            }
            return i;
        }

        private static int SkipLiteral(string query, int i)
        {
            if (i + 2 < query.Length && query[i + 1] == '"' && query[i + 2] == '"')
            {
                int end = query.IndexOf("\"\"\"", i + 3, StringComparison.Ordinal);
                return end < 0 ? -1 : end + 3;
            }
            return SkipQuotedText(query, i);
        }

        private static int SkipParens(string query, int open)
        {
            int nest = 0;
            int i = open;
            while (i < query.Length)
            {
                char c = query[i];
                if (c == '"')
                {
                    i = SkipQuotedText(query, i);
                    if (i < 0)
                    {
                        return -1;
                    }
                    continue;
                }
                if (c == '#')
                {
                    // Inside parentheses a comment extends to LF, including any CR.
                    int lf = query.IndexOf('\n', i);
                    i = lf < 0 ? query.Length : lf + 1;
                    continue;
                }
                if (c == '(')
                {
                    nest++;
                }
                else if (c == ')' && --nest == 0)
                {
                    return i;
                }
                i++;
            }
            return -1;
        }

        private static int SkipQuotedText(string query, int i)
        {
            i++;
            while (i < query.Length && query[i] != '"')
            {
                i += query[i] == '\\' ? 2 : 1;
            }
            return i < query.Length ? i + 1 : -1;
        }
    }
}
