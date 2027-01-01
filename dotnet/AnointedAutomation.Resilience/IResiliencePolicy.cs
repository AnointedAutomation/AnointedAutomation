// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Resilience
{
    /// <summary>
    /// One resilience rule that runs a caller-provided operation, such as a retry or a timeout.
    /// </summary>
    public interface IResiliencePolicy
    {
        /// <summary>
        /// Runs the operation under this policy.
        /// </summary>
        /// <typeparam name="T">The result type of the operation.</typeparam>
        /// <param name="operation">The work to run. It receives the cancellation token the policy passes on.</param>
        /// <param name="cancellationToken">The caller's cancellation token.</param>
        /// <returns>The result of the operation.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="operation"/> is null.</exception>
        Task<T> ExecuteAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken cancellationToken);
    }
}
