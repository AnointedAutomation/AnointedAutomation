// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;

namespace AnointedAutomation.ETL
{
    /// <summary>
    /// Bounded REST/JSON target over the provider-neutral <see cref="ITargetAdapter"/> contract.
    /// Writes require a write spec in the profile and an approval pinned to the exact profile hash.
    /// Only approved methods, endpoints and fields are used, every request carries a deterministic
    /// idempotency key, POST is never retried after an uncertain outcome, and a lost response after
    /// commit is reported as <see cref="WriteStatus.UnknownOutcome"/> for readback reconciliation.
    /// </summary>
    public sealed class RestJsonTargetAdapter : ITargetAdapter
    {
        private readonly HashSet<string> allowedFields;
        private readonly ICredentialProvider credentialProvider;
        private readonly HttpClient httpClient;
        private readonly RestJsonLimits limits;
        private readonly RestJsonProfile profile;
        private readonly RestJsonTransportOptions transport;
        private RestJsonWriteStats stats;

        /// <summary>Creates an approved REST/JSON target adapter.</summary>
        /// <param name="profile">The versioned connector profile with a write contract.</param>
        /// <param name="approval">The approval pinned to the profile hash.</param>
        /// <param name="limits">The explicit request bounds.</param>
        /// <param name="transport">The transport hooks (DNS resolver, delay, clock).</param>
        /// <param name="httpClient">The caller-injected HTTP client.</param>
        /// <param name="credentialProvider">The credential provider that resolves the auth secret.</param>
        public RestJsonTargetAdapter(RestJsonProfile profile, RestJsonWriteApproval approval, RestJsonLimits limits, RestJsonTransportOptions transport, HttpClient httpClient, ICredentialProvider credentialProvider)
        {
            if (profile == null) { throw new ArgumentNullException(nameof(profile)); }
            if (approval == null) { throw new ArgumentNullException(nameof(approval)); }
            if (limits == null) { throw new ArgumentNullException(nameof(limits)); }
            if (transport == null) { throw new ArgumentNullException(nameof(transport)); }
            if (httpClient == null) { throw new ArgumentNullException(nameof(httpClient)); }
            if (credentialProvider == null) { throw new ArgumentNullException(nameof(credentialProvider)); }
            if (profile.Write == null)
            {
                throw new InvalidOperationException("The profile has no approved write contract; the target is read-only.");
            }

            if (!approval.IsCurrentFor(profile))
            {
                throw new InvalidOperationException("The write approval does not match the current profile hash; re-approval is required.");
            }

            this.profile = profile;
            this.limits = limits;
            this.transport = transport;
            this.httpClient = httpClient;
            this.credentialProvider = credentialProvider;
            allowedFields = new HashSet<string>(profile.Write.AllowedFields, StringComparer.Ordinal);
            stats = new RestJsonWriteStats(0, 0, 0);
        }

        /// <summary>Gets the target capabilities.</summary>
        public ProviderCapabilities Capabilities
        {
            get
            {
                RestJsonWriteSpec write = profile.Write!;
                bool canReadBack = write.FindPathTemplate != null;
                bool canUpsert = write.UpsertMethod.HasValue;
                return new ProviderCapabilities(false, true, canUpsert, canReadBack, false);
            }
        }

        /// <summary>Gets the connector name from the profile.</summary>
        public string Name
        {
            get { return profile.Name; }
        }

        /// <summary>Gets the latest write accounting snapshot.</summary>
        public RestJsonWriteStats Stats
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

        /// <summary>Reads back one record by key when the profile declares an approved find path.</summary>
        /// <param name="targetKey">The target key.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The existing record, or null when the server returns 404 or no matching row.</returns>
        public async Task<JsonObject?> FindByKeyAsync(string targetKey, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(targetKey)) { throw new ArgumentException("The target key must not be empty.", nameof(targetKey)); }
            RestJsonWriteSpec write = profile.Write!;
            if (write.FindPathTemplate == null)
            {
                throw new InvalidOperationException("The approved write contract has no find path for readback.");
            }

            RestJsonRequestExecutor executor = new RestJsonRequestExecutor(profile, limits, transport, httpClient, credentialProvider);
            string path = write.FindPathTemplate.Replace("{id}", Uri.EscapeDataString(targetKey), StringComparison.Ordinal);
            Uri uri = executor.BuildApprovedUri(path, Array.Empty<KeyValuePair<string, string>>());
            RestJsonResponse? response = await TryReadFindAsync(executor, uri, cancellationToken).ConfigureAwait(false);
            if (response == null)
            {
                return null;
            }

            UpdateStats(executor);
            if (response.StatusCode == 404)
            {
                return null;
            }

            JsonNode root = RestJsonJson.Parse(response.Body);
            JsonNode? node = RestJsonRequestExecutor.Navigate(root, profile.RecordPath);
            if (node is JsonObject obj)
            {
                return obj;
            }

            if (node is JsonArray array)
            {
                for (int i = 0; i < array.Count; i++)
                {
                    if (array[i] is JsonObject candidate)
                    {
                        string? key = RestJsonJson.ReadKeyString(candidate, profile.KeyFieldPath);
                        if (string.Equals(key, targetKey, StringComparison.Ordinal))
                        {
                            return candidate;
                        }
                    }
                }

                return null;
            }

            throw new RestJsonException("malformed-body", "The readback response does not contain a record object.");
        }

        /// <summary>Writes one row by target key using only approved methods, paths and fields.</summary>
        /// <param name="targetKey">The target key.</param>
        /// <param name="row">The mapped row.</param>
        /// <param name="mode">Insert or Upsert.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>A receipt that never carries a secret or response body.</returns>
        public async Task<WriteReceipt> WriteAsync(string targetKey, JsonObject row, ApplyMode mode, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(targetKey)) { throw new ArgumentException("The target key must not be empty.", nameof(targetKey)); }
            if (row == null) { throw new ArgumentNullException(nameof(row)); }
            RestJsonWriteSpec write = profile.Write!;

            RestJsonWriteMethod method = SelectMethod(write, mode);
            if (method == RestJsonWriteMethod.Unknown)
            {
                return new WriteReceipt(WriteStatus.Failed, "The apply mode " + mode.ToString() + " is not approved for this target.");
            }

            JsonObject body = new JsonObject();
            foreach (KeyValuePair<string, JsonNode?> entry in row)
            {
                if (!allowedFields.Contains(entry.Key))
                {
                    return new WriteReceipt(WriteStatus.Failed, "The field '" + entry.Key + "' is not in the approved write fields; nothing was sent.");
                }

                body[entry.Key] = entry.Value == null ? null : entry.Value.DeepClone();
            }

            RestJsonRequestExecutor executor = new RestJsonRequestExecutor(profile, limits, transport, httpClient, credentialProvider);
            string path = write.WritePathTemplate!.Replace("{id}", Uri.EscapeDataString(targetKey), StringComparison.Ordinal);
            Uri uri = executor.BuildApprovedUri(path, Array.Empty<KeyValuePair<string, string>>());
            string? idempotencyHeader = write.IdempotencyHeader;
            string? idempotencyValue = null;
            if (idempotencyHeader != null)
            {
                idempotencyValue = ComputeIdempotencyKey(targetKey);
            }

            RestJsonResponse response;
            try
            {
                response = await executor.SendWriteAsync(ToHttpMethod(method), uri, body.ToJsonString(), idempotencyHeader, idempotencyValue, cancellationToken).ConfigureAwait(false);
            }
            catch (RestJsonException ex)
            {
                LogMessage.Warning("REST/JSON write request failed for target '" + profile.Name + "'.", ex);
                UpdateStats(executor);
                if (string.Equals(ex.Code, "request-timeout", StringComparison.Ordinal) || string.Equals(ex.Code, "transport-failure", StringComparison.Ordinal))
                {
                    return new WriteReceipt(WriteStatus.UnknownOutcome, "The write request failed after sending and its outcome is unknown; reconcile by readback before retry.");
                }

                throw;
            }

            UpdateStats(executor);
            return EvaluateWriteStatus(response.StatusCode);
        }

        private static WriteReceipt EvaluateWriteStatus(int status)
        {
            if (status >= 200 && status < 300)
            {
                return new WriteReceipt(WriteStatus.Applied, "HTTP " + status.ToString(CultureInfo.InvariantCulture) + " applied.");
            }

            if (status >= 300 && status < 400)
            {
                return new WriteReceipt(WriteStatus.Failed, "The server returned a redirect; redirects are not followed.");
            }

            if (status == 409)
            {
                return new WriteReceipt(WriteStatus.Failed, "The target key already exists (HTTP 409).");
            }

            if (status == 429)
            {
                return new WriteReceipt(WriteStatus.Failed, "The server rate limited the write after retries (HTTP 429).");
            }

            if (status >= 400 && status < 500)
            {
                return new WriteReceipt(WriteStatus.Failed, "The server rejected the write (HTTP " + status.ToString(CultureInfo.InvariantCulture) + ").");
            }

            return new WriteReceipt(WriteStatus.UnknownOutcome, "The server returned HTTP " + status.ToString(CultureInfo.InvariantCulture) + "; the write outcome is unknown and must be reconciled before retry.");
        }

        private static RestJsonWriteMethod SelectMethod(RestJsonWriteSpec write, ApplyMode mode)
        {
            if (mode == ApplyMode.Insert)
            {
                if (write.InsertMethod.HasValue) { return write.InsertMethod.Value; }
                return RestJsonWriteMethod.Unknown;
            }

            if (mode == ApplyMode.Upsert)
            {
                if (write.UpsertMethod.HasValue) { return write.UpsertMethod.Value; }
                return RestJsonWriteMethod.Unknown;
            }

            return RestJsonWriteMethod.Unknown;
        }

        private static HttpMethod ToHttpMethod(RestJsonWriteMethod method)
        {
            if (method == RestJsonWriteMethod.Post) { return HttpMethod.Post; }
            if (method == RestJsonWriteMethod.Put) { return HttpMethod.Put; }
            if (method == RestJsonWriteMethod.Patch) { return HttpMethod.Patch; }
            throw new RestJsonException("unsupported-method", "The write method is not supported.");
        }

        private string ComputeIdempotencyKey(string targetKey)
        {
            string material = profile.ComputeHash() + ":" + targetKey;
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(material)));
        }

        private async Task<RestJsonResponse?> TryReadFindAsync(RestJsonRequestExecutor executor, Uri uri, CancellationToken cancellationToken)
        {
            try
            {
                return await executor.SendReadAsync(HttpMethod.Get, uri, limits.MaxResponseBytes, cancellationToken).ConfigureAwait(false);
            }
            catch (RestJsonException ex)
            {
                LogMessage.Warning("REST/JSON readback request failed for target '" + profile.Name + "'.", ex);
                UpdateStats(executor);
                if (string.Equals(ex.Code, "http-404", StringComparison.Ordinal))
                {
                    return null;
                }

                throw;
            }
        }

        private void UpdateStats(RestJsonRequestExecutor executor)
        {
            RestJsonWriteStats previous = stats;
            stats = new RestJsonWriteStats(previous.RequestsSent + 1, executor.Retries, executor.AuthRefreshes);
        }
    }
}
