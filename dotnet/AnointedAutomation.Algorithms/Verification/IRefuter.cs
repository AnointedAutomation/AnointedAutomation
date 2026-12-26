// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Algorithms.Verification
{
    /// <summary>
    /// Tries to refute one finding by running the test its <see cref="Finding.RefutedIf"/> names. It is a separate type
    /// from whatever produced the finding, so the check stays independent of the claim it checks.
    /// </summary>
    /// <typeparam name="TFinding">The finding type.</typeparam>
    public interface IRefuter<TFinding>
        where TFinding : Finding
    {
        /// <summary>
        /// Runs the refutation test for one finding.
        /// </summary>
        /// <param name="finding">The finding to test. Its prediction is already locked.</param>
        /// <param name="cancellationToken">Cancels the test. Must be honored: the run waits for every started test to
        /// end before it throws on cancellation, and throwing <see cref="System.OperationCanceledException"/> from here
        /// cancels the whole run.</param>
        /// <returns>The verdict and the reasoning behind it.</returns>
        Task<RefutationResult> RefuteAsync(TFinding finding, CancellationToken cancellationToken);
    }
}
