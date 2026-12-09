// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Voice.Chat
{
    /// <summary>
    /// The chat relay's storage seam: device bundles, offline queues and the owner's abuse report queue. The MongoDB
    /// implementation lives in the hosting repository; <see cref="InMemoryChatStore"/> serves tests and small deployments.
    /// </summary>
    public interface IChatStore
    {
        /// <summary>
        /// Stores or replaces a device bundle. The first publish fixes the device's identity key; a later publish with a
        /// different key returns <see cref="ChatStatus.IdentityMismatch"/>, and a user above its device cap gets
        /// <see cref="ChatStatus.TooManyRecipients"/>.
        /// </summary>
        /// <param name="userId">The authenticated user id.</param>
        /// <param name="deviceId">The device id.</param>
        /// <param name="bundle">The public bundle.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The publish result.</returns>
        Task<ChatStatus> PublishBundleAsync(string userId, string deviceId, ChatBundle bundle, CancellationToken ct);

        /// <summary>Returns one bundle per device of a user, removing one one-time prekey per device.</summary>
        /// <param name="userId">The user whose devices are fetched.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>One entry per device, or an empty list for an unknown user.</returns>
        Task<IReadOnlyList<ChatDeviceBundle>> ClaimBundlesAsync(string userId, CancellationToken ct);

        /// <summary>Queues one envelope for one device, or returns <see cref="ChatStatus.QueueFull"/>.</summary>
        /// <param name="deviceId">The recipient device.</param>
        /// <param name="message">The queued message.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The enqueue result.</returns>
        Task<ChatStatus> EnqueueAsync(string deviceId, ChatQueuedMessage message, CancellationToken ct);

        /// <summary>
        /// Returns true when one device queue can take <paramref name="count"/> more messages without exceeding its
        /// limit, so a fan-out can check every recipient before it queues any.
        /// </summary>
        /// <param name="deviceId">The recipient device.</param>
        /// <param name="count">The number of messages the fan-out would queue for that device.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>True when the queue has room for every message.</returns>
        Task<bool> CanEnqueueAsync(string deviceId, int count, CancellationToken ct);

        /// <summary>Reads up to <paramref name="max"/> queued messages without removing them, dropping expired ones.</summary>
        /// <param name="deviceId">The device whose queue is read.</param>
        /// <param name="max">The maximum number of messages.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The messages in queue order.</returns>
        Task<IReadOnlyList<ChatQueuedMessage>> PeekQueueAsync(string deviceId, int max, CancellationToken ct);

        /// <summary>Removes one acknowledged message from a device queue.</summary>
        /// <param name="deviceId">The device whose message is acknowledged.</param>
        /// <param name="messageId">The 16 byte message id.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A task that completes when the message is gone.</returns>
        Task AcknowledgeAsync(string deviceId, ReadOnlyMemory<byte> messageId, CancellationToken ct);

        /// <summary>Finds the user that owns a device.</summary>
        /// <param name="deviceId">The device id.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The user id, or null when the device never published.</returns>
        Task<string?> FindUserOfDeviceAsync(string deviceId, CancellationToken ct);

        /// <summary>
        /// Stores an abuse report and returns its id. The same reporter and message id returns the existing id, so a
        /// duplicate report does not create a second row.
        /// </summary>
        /// <param name="report">The verified report.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The report id.</returns>
        Task<string> SubmitReportAsync(ChatReport report, CancellationToken ct);

        /// <summary>Reads one page of the report queue, newest first, optionally after a cursor id.</summary>
        /// <param name="state">The state to list.</param>
        /// <param name="afterId">The last id of the previous page, or null for the first page.</param>
        /// <param name="pageSize">The maximum rows.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The report summaries.</returns>
        Task<IReadOnlyList<ChatReportSummary>> ListReportsAsync(ChatReportState state, string? afterId, int pageSize, CancellationToken ct);

        /// <summary>Reads one full report.</summary>
        /// <param name="reportId">The report id.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The report, or null.</returns>
        Task<ChatReport?> GetReportAsync(string reportId, CancellationToken ct);

        /// <summary>Moves a report to a new state and records who resolved it and why.</summary>
        /// <param name="reportId">The report id.</param>
        /// <param name="newState">The new state.</param>
        /// <param name="resolvedBy">The owner who acted.</param>
        /// <param name="note">The decision note.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>True when the report existed.</returns>
        Task<bool> ResolveReportAsync(string reportId, ChatReportState newState, string resolvedBy, string note, CancellationToken ct);
    }
}
