// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;

namespace AnointedAutomation.ETL
{
    /// <summary>Shared JSON parsing for REST/JSON responses.</summary>
    internal static class RestJsonJson
    {
        public static JsonNode Parse(byte[] body)
        {
            if (body.Length == 0)
            {
                throw new RestJsonException("malformed-body", "The response body is empty.");
            }

            try
            {
                JsonNode? node = JsonNode.Parse(body);
                if (node == null)
                {
                    throw new RestJsonException("malformed-body", "The response body is null.");
                }

                return node;
            }
            catch (JsonException ex)
            {
                LogMessage.Warning("REST/JSON response body is not valid JSON.", ex);
                throw new RestJsonException("malformed-body", "The response body is not valid JSON.", ex);
            }
        }

        public static string? ReadKeyString(JsonNode? record, string keyFieldPath)
        {
            JsonNode? node = RestJsonRequestExecutor.Navigate(record, keyFieldPath);
            if (node is JsonValue value)
            {
                if (value.TryGetValue<string>(out string? text) && !string.IsNullOrWhiteSpace(text))
                {
                    return text;
                }

                if (value.TryGetValue<long>(out long number))
                {
                    return number.ToString(CultureInfo.InvariantCulture);
                }
            }

            return null;
        }
    }

    /// <summary>
    /// Generic REST/JSON business API source over the provider-neutral <see cref="ISourceAdapter"/> contract.
    /// It uses a caller-injected <see cref="HttpClient"/> and opaque credential refs resolved at execution time,
    /// follows only approved same-origin paths, and enforces page, row, byte, time, quota and retry bounds.
    /// </summary>
    public sealed class RestJsonSourceAdapter : ISourceAdapter
    {
        private readonly ICredentialProvider credentialProvider;
        private readonly HttpClient httpClient;
        private readonly RestJsonLimits limits;
        private readonly RestJsonProfile profile;
        private readonly RestJsonTransportOptions transport;
        private RestJsonReadStats stats;

        /// <summary>Creates a read-only REST/JSON source adapter.</summary>
        /// <param name="profile">The versioned connector profile.</param>
        /// <param name="limits">The explicit read bounds.</param>
        /// <param name="transport">The transport hooks (DNS resolver, delay, clock).</param>
        /// <param name="httpClient">The caller-injected HTTP client.</param>
        /// <param name="credentialProvider">The credential provider that resolves the auth secret.</param>
        public RestJsonSourceAdapter(RestJsonProfile profile, RestJsonLimits limits, RestJsonTransportOptions transport, HttpClient httpClient, ICredentialProvider credentialProvider)
        {
            if (profile == null) { throw new ArgumentNullException(nameof(profile)); }
            if (limits == null) { throw new ArgumentNullException(nameof(limits)); }
            if (transport == null) { throw new ArgumentNullException(nameof(transport)); }
            if (httpClient == null) { throw new ArgumentNullException(nameof(httpClient)); }
            if (credentialProvider == null) { throw new ArgumentNullException(nameof(credentialProvider)); }
            this.profile = profile;
            this.limits = limits;
            this.transport = transport;
            this.httpClient = httpClient;
            this.credentialProvider = credentialProvider;
            stats = new RestJsonReadStats(0, 0, 0, 0, 0, 0);
        }

        /// <summary>Gets the source capabilities (read only).</summary>
        public ProviderCapabilities Capabilities
        {
            get { return new ProviderCapabilities(true, false, false, false, false); }
        }

        /// <summary>Gets the connector name from the profile.</summary>
        public string Name
        {
            get { return profile.Name; }
        }

        /// <summary>Gets the latest read accounting snapshot.</summary>
        public RestJsonReadStats Stats
        {
            get { return stats; }
        }

        /// <summary>Returns the declared schema from the profile.</summary>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The declared schema.</returns>
        public Task<DataSchema> DiscoverSchemaAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(profile.Schema);
        }

        /// <summary>Returns a stable fingerprint of the approved profile (no request is made and no secret is included).</summary>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The fingerprint.</returns>
        public Task<string> GetFingerprintAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult("rest-json:" + profile.ComputeHash());
        }

        /// <summary>Reads records in stable page order with stable-id de-duplication and bounded paging.</summary>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Records streamed across approved pages.</returns>
        public async IAsyncEnumerable<SourceRecord> ReadAsync([EnumeratorCancellation] CancellationToken cancellationToken)
        {
            RestJsonRequestExecutor executor = new RestJsonRequestExecutor(profile, limits, transport, httpClient, credentialProvider);
            ReadState state = new ReadState();
            HashSet<string> seenIds = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> seenMarkers = new HashSet<string>(StringComparer.Ordinal);
            PagingCursor cursor = new PagingCursor(profile);

            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (state.PagesFetched >= limits.MaxPages)
                {
                    throw new RestJsonException("max-pages-exceeded", "The source exceeded the configured page limit of " + limits.MaxPages.ToString(CultureInfo.InvariantCulture) + ".");
                }

                Uri requestUri = cursor.NextUri != null ? cursor.NextUri : BuildPageUri(executor, cursor);
                long remaining = limits.MaxResponseBytes - state.BytesReceived;
                if (remaining < 1)
                {
                    throw new RestJsonException("response-too-large", "The source exceeded the configured byte limit.");
                }

                RestJsonResponse response = await executor.SendReadAsync(HttpMethod.Get, requestUri, remaining, cancellationToken).ConfigureAwait(false);
                state.PagesFetched++;
                state.BytesReceived += response.Body.Length;
                JsonNode root = RestJsonJson.Parse(response.Body);
                JsonArray items = ExtractItems(root);
                List<SourceRecord> pageRecords = CollectPageRecords(items, seenIds, state);
                for (int i = 0; i < pageRecords.Count; i++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    yield return pageRecords[i];
                }

                if (AdvancePagination(root, response, items.Count, cursor, pageRecords.Count, seenMarkers))
                {
                    break;
                }
            }

            stats = new RestJsonReadStats(state.PagesFetched, state.RowsYielded, state.BytesReceived, state.DuplicatesSkipped, executor.Retries, executor.AuthRefreshes);
        }

        private List<SourceRecord> CollectPageRecords(JsonArray items, HashSet<string> seenIds, ReadState state)
        {
            List<SourceRecord> records = new List<SourceRecord>();
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] is not JsonObject item)
                {
                    throw new RestJsonException("malformed-record", "The response record at position " + i.ToString(CultureInfo.InvariantCulture) + " is not a JSON object.");
                }

                string? id = RestJsonJson.ReadKeyString(item, profile.KeyFieldPath);
                if (id == null)
                {
                    throw new RestJsonException("missing-stable-id", "A source record is missing the stable id field '" + profile.KeyFieldPath + "'.");
                }

                if (!seenIds.Add(id))
                {
                    state.DuplicatesSkipped++;
                    continue;
                }

                if (state.RowsYielded >= limits.MaxRows)
                {
                    throw new RestJsonException("max-rows-exceeded", "The source exceeded the configured row limit of " + limits.MaxRows.ToString(CultureInfo.InvariantCulture) + ".");
                }

                state.RowsYielded++;
                records.Add(new SourceRecord(id, item));
            }

            return records;
        }

        private bool AdvancePagination(JsonNode root, RestJsonResponse response, int itemCount, PagingCursor cursor, int pageRecordCount, HashSet<string> seenMarkers)
        {
            NextDecision decision = DecideNext(root, response, itemCount, cursor);
            Console.WriteLine($"[DEBUG] AdvancePagination: decision.Done={decision.Done}, decision.Marker={decision.Marker}, pageRecordCount={pageRecordCount}, itemCount={itemCount}");
            if (decision.Done)
            {
                return true;
            }

            if (pageRecordCount == 0 && itemCount > 0)
            {
                Console.WriteLine($"[DEBUG]   Throwing pagination-loop: pageRecordCount=0, itemCount>0");
                throw new RestJsonException("pagination-loop", "The next page returned no new records; pagination is looping or shifting.");
            }

            if (decision.Marker != null)
            {
                Console.WriteLine($"[DEBUG]   Checking marker: {decision.Marker}, seenMarkers={string.Join(",", seenMarkers)}");
                if (!seenMarkers.Add(decision.Marker))
                {
                    Console.WriteLine($"[DEBUG]   Throwing pagination-loop: marker already seen");
                    throw new RestJsonException("pagination-loop", "Pagination repeated a cursor or link.");
                }
            }

            return false;
        }

        private Uri BuildPageUri(RestJsonRequestExecutor executor, PagingCursor cursor)
        {
            List<KeyValuePair<string, string>> query = new List<KeyValuePair<string, string>>();
            foreach (KeyValuePair<string, string> entry in profile.Query)
            {
                query.Add(entry);
            }

            if (profile.Paging.Kind == RestJsonPagingKind.Page)
            {
                query.Add(new KeyValuePair<string, string>(profile.Paging.PageParameter!, cursor.PageNumber.ToString(CultureInfo.InvariantCulture)));
                query.Add(new KeyValuePair<string, string>(profile.Paging.PageSizeParameter!, profile.Paging.PageSize!.Value.ToString(CultureInfo.InvariantCulture)));
            }
            else if (profile.Paging.Kind == RestJsonPagingKind.Offset)
            {
                query.Add(new KeyValuePair<string, string>(profile.Paging.OffsetParameter!, cursor.Offset.ToString(CultureInfo.InvariantCulture)));
                query.Add(new KeyValuePair<string, string>(profile.Paging.PageSizeParameter!, profile.Paging.PageSize!.Value.ToString(CultureInfo.InvariantCulture)));
            }
            else if (profile.Paging.Kind == RestJsonPagingKind.Cursor && cursor.Cursor != null)
            {
                query.Add(new KeyValuePair<string, string>(profile.Paging.CursorParameter!, cursor.Cursor));
            }

            return executor.BuildApprovedUri(profile.SourcePath, query);
        }

        private JsonArray ExtractItems(JsonNode root)
        {
            JsonNode? node = RestJsonRequestExecutor.Navigate(root, profile.RecordPath);
            if (node is JsonArray array)
            {
                return array;
            }

            throw new RestJsonException("malformed-body-extract", "The response record path '" + profile.RecordPath + "' is not a JSON array.");
        }

        private NextDecision DecideNext(JsonNode root, RestJsonResponse response, int itemCount, PagingCursor cursor)
        {
            if (profile.Paging.Kind == RestJsonPagingKind.None)
            {
                return NextDecision.End;
            }

            if (profile.Paging.Kind == RestJsonPagingKind.Cursor)
            {
                return DecideCursorNext(root, cursor);
            }

            if (profile.Paging.Kind == RestJsonPagingKind.NextLink)
            {
                return DecideLinkNext(root, response, cursor);
            }

            return DecideCountNext(itemCount, cursor);
        }

        private NextDecision DecideCursorNext(JsonNode root, PagingCursor cursor)
        {
            string cursorPath = profile.Paging.CursorPath!;
            JsonNode? node = RestJsonRequestExecutor.Navigate(root, cursorPath);
            string? next = ReadNonEmptyString(node);
            if (next == null)
            {
                return NextDecision.End;
            }

            cursor.Cursor = next;
            return NextDecision.Continue("cursor:" + next);
        }

        private NextDecision DecideLinkNext(JsonNode root, RestJsonResponse response, PagingCursor cursor)
        {
            JsonNode? node = RestJsonRequestExecutor.Navigate(root, profile.Paging.NextLinkPath!);
            string? link = ReadNonEmptyString(node);
            if (link == null)
            {
                return NextDecision.End;
            }

            Uri candidate;
            bool isAbsoluteUri = link.Contains("://", StringComparison.Ordinal);
            if (!isAbsoluteUri)
            {
                candidate = new Uri(response.FinalUri, link);
            }
            else
            {
                candidate = new Uri(link, UriKind.Absolute);
            }

            RestJsonEgressGuard.EnsureApprovedTarget(profile.BaseUrl, RestJsonRequestExecutor.BuildApprovedPath(profile.BaseUrl, profile.SourcePath), candidate);
            cursor.NextUri = candidate;
            return NextDecision.Continue("link:" + candidate.AbsoluteUri);
        }

        private NextDecision DecideCountNext(int itemCount, PagingCursor cursor)
        {
            if (itemCount < profile.Paging.PageSize!.Value)
            {
                return NextDecision.End;
            }

            if (profile.Paging.Kind == RestJsonPagingKind.Page)
            {
                cursor.PageNumber++;
                return NextDecision.Continue("page:" + cursor.PageNumber.ToString(CultureInfo.InvariantCulture));
            }

            cursor.Offset += profile.Paging.OffsetStep!.Value;
            return NextDecision.Continue(null);
        }

        private static string? ReadNonEmptyString(JsonNode? node)
        {
            if (node is JsonValue value && value.TryGetValue<string>(out string? text) && !string.IsNullOrWhiteSpace(text))
            {
                return text;
            }

            return null;
        }

        private sealed class ReadState
        {
            public long BytesReceived { get; set; }
            public int DuplicatesSkipped { get; set; }
            public int PagesFetched { get; set; }
            public int RowsYielded { get; set; }
        }

        private sealed class PagingCursor
        {
            public PagingCursor(RestJsonProfile profile)
            {
                if (profile.Paging.Kind == RestJsonPagingKind.Page)
                {
                    PageNumber = profile.Paging.PageStart ?? throw new InvalidOperationException("The profile uses the Page paging mode but PageStart is missing.");
                }

                if (profile.Paging.Kind == RestJsonPagingKind.Offset)
                {
                    Offset = profile.Paging.OffsetStart ?? throw new InvalidOperationException("The profile uses the Offset paging mode but OffsetStart is missing.");
                }
            }

            public string? Cursor { get; set; }
            public Uri? NextUri { get; set; }
            public int Offset { get; set; }
            public int PageNumber { get; set; }
        }

        private sealed class NextDecision
        {
            public static readonly NextDecision End = new NextDecision(true, null);

            private NextDecision(bool done, string? marker)
            {
                Done = done;
                Marker = marker;
            }

            public bool Done { get; }
            public string? Marker { get; }

            public static NextDecision Continue(string? marker)
            {
                return new NextDecision(false, marker);
            }
        }
    }
}
