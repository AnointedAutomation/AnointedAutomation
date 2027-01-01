// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Enums;
using AnointedAutomation.Payments.Reconciliation;

namespace AnointedAutomation.Payments.Tests.Reconciliation
{
    /// <summary>
    /// A fake status source whose answer a test supplies as a delegate.
    /// </summary>
    /// <param name="provider">The provider this source answers for.</param>
    /// <param name="handler">The delegate that answers each query.</param>
    internal sealed class FakePaymentStatusSource(
        PaymentProvider provider,
        Func<string, string?, CancellationToken, Task<ProviderStatusSnapshot>> handler) : IPaymentStatusSource
    {
        /// <summary>
        /// Gets the provider this source answers for.
        /// </summary>
        public PaymentProvider Provider { get; } = provider;

        /// <summary>
        /// Gets the internal references queried, in call order.
        /// </summary>
        public List<string> QueriedReferences { get; } = new List<string>();

        /// <summary>
        /// Builds a source that always answers with the same snapshot.
        /// </summary>
        /// <param name="provider">The provider this source answers for.</param>
        /// <param name="snapshot">The snapshot to return.</param>
        /// <returns>The source.</returns>
        public static FakePaymentStatusSource Fixed(PaymentProvider provider, ProviderStatusSnapshot snapshot)
        {
            return new FakePaymentStatusSource(
                provider,
                (internalReference, externalReference, cancellationToken) => Task.FromResult(snapshot));
        }

        /// <inheritdoc />
        public Task<ProviderStatusSnapshot> QueryStatusAsync(string internalReference, string? externalReference, CancellationToken cancellationToken)
        {
            QueriedReferences.Add(internalReference);
            return handler(internalReference, externalReference, cancellationToken);
        }
    }
}
