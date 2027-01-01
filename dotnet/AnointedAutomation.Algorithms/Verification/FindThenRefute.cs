// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Algorithms.Verification
{
    /// <summary>
    /// Find, then try to refute: an independent refuter tests every candidate finding, and only findings it fails to
    /// refute survive. Act only on <see cref="FindThenRefuteResult{TFinding}.Survivors"/>.
    /// </summary>
    public static class FindThenRefute
    {
        /// <summary>
        /// Locks every prediction, screens statistical findings (one: p &lt;= alpha; several: Benjamini and Hochberg at
        /// their shared alpha), then runs the refuter on the rest with bounded concurrency and splits the findings by
        /// verdict. Act only on <see cref="FindThenRefuteResult{TFinding}.Survivors"/>: weakened and untestable findings
        /// are reported, never acted on.
        /// </summary>
        /// <typeparam name="TFinding">The finding type.</typeparam>
        /// <param name="findings">The candidate findings. No null entries.</param>
        /// <param name="refuter">The independent refuter.</param>
        /// <param name="maxConcurrency">The most refutations running at once. At least 1.</param>
        /// <param name="maxAuxiliaryRescues">The most auxiliary-only rescues a finding may have; one more makes it
        /// refuted. At least 0.</param>
        /// <param name="onRefuterError">Called with the finding and the exception when the refuter throws, so the
        /// consumer logs it. The finding is then untestable.</param>
        /// <param name="cancellationToken">Cancels the run. Each refuter is given a token linked to it and must honor
        /// that token: on cancellation the run stops starting refutations, waits for the running ones to end, then
        /// throws, and no <paramref name="onRefuterError"/> call happens after it has ended. An
        /// <see cref="OperationCanceledException"/> ends the run only when that token is cancelled; otherwise (for
        /// example an HttpClient timeout) it is an error of that one refuter: <paramref name="onRefuterError"/> is
        /// called, that finding is untestable and the others go on.</param>
        /// <returns>The findings split by verdict, each list in input order.</returns>
        /// <exception cref="ArgumentNullException">An argument or a finding is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxConcurrency"/> is below 1 or
        /// <paramref name="maxAuxiliaryRescues"/> is below 0.</exception>
        /// <exception cref="ArgumentException">Several statistical findings do not share one alpha.</exception>
        /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
        [Algorithm(
            "find-then-refute",
            "Adversarial verification: act only on findings an independent refuter fails to refute.",
            "findings (IReadOnlyList<Finding>), refuter (IRefuter), maxConcurrency (int >= 1), maxAuxiliaryRescues (int >= 0), onRefuterError, cancellationToken",
            "survivors, refuted, weakened, untestable (each in input order)",
            "flagged refunds -> refuter argues each is legitimate -> act only on survivors",
            inProcessOnly = true)]
        public static async Task<FindThenRefuteResult<TFinding>> RunAsync<TFinding>(
            IReadOnlyList<TFinding> findings,
            IRefuter<TFinding> refuter,
            int maxConcurrency,
            int maxAuxiliaryRescues,
            Action<TFinding, Exception> onRefuterError,
            CancellationToken cancellationToken)
            where TFinding : Finding
        {
            Validate(findings, refuter, maxConcurrency, maxAuxiliaryRescues, onRefuterError);
            cancellationToken.ThrowIfCancellationRequested();
            for (int i = 0; i < findings.Count; i++)
            {
                findings[i].LockPrediction();
            }

            VerifiedFinding<TFinding>?[] results = new VerifiedFinding<TFinding>?[findings.Count];
            ScreenStatistical(findings, results);

            using (CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
            {
                RefutationRun<TFinding> run = new RefutationRun<TFinding>(
                    refuter, maxConcurrency, maxAuxiliaryRescues, onRefuterError, results, linked);
                List<Task> running = new List<Task>();
                try
                {
                    for (int i = 0; i < findings.Count; i++)
                    {
                        if (results[i] == null)
                        {
                            await run.Slots.WaitAsync(linked.Token).ConfigureAwait(false);
                            running.Add(run.RefuteOneAsync(findings[i], i));
                        }
                    }

                    await Task.WhenAll(running).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    // The caller cancelled or a refutation rethrew cancellation: stop the rest, wait for every
                    // refutation already running and observe its outcome, then rethrow the original exception, so no
                    // callback or slot release happens after this method has ended.
                    await linked.CancelAsync().ConfigureAwait(false);
                    await Task.WhenAny(Task.WhenAll(running)).ConfigureAwait(false);
                    ObserveAll(running);
                    throw;
                }
            }

            return Partition(results);
        }

        /// <summary>
        /// Benjamini and Hochberg (1995): which of m hypotheses to reject so the expected false discovery rate stays at
        /// most q. Sort the p-values, take the largest rank k with p(k) &lt;= k / m * q, and reject ranks 1 to k.
        /// </summary>
        /// <param name="pValues">The p-values.</param>
        /// <param name="q">The false discovery rate.</param>
        /// <returns>For each p-value, in input order, whether its null hypothesis is rejected.</returns>
        internal static bool[] BenjaminiHochberg(IReadOnlyList<double> pValues, double q)
        {
            int m = pValues.Count;
            int[] order = new int[m];
            for (int i = 0; i < m; i++)
            {
                order[i] = i;
            }

            Array.Sort(order, (left, right) =>
            {
                int byValue = pValues[left].CompareTo(pValues[right]);
                return byValue != 0 ? byValue : left.CompareTo(right);
            });

            int largestRank = 0;
            for (int rank = 1; rank <= m; rank++)
            {
                if (pValues[order[rank - 1]] <= rank * q / m)
                {
                    largestRank = rank;
                }
            }

            bool[] rejected = new bool[m];
            for (int rank = 1; rank <= largestRank; rank++)
            {
                rejected[order[rank - 1]] = true;
            }

            return rejected;
        }

        /// <summary>Reads each task's exception so a failed refutation is not reported as unobserved.</summary>
        /// <param name="running">The finished refutations.</param>
        private static void ObserveAll(List<Task> running)
        {
            for (int i = 0; i < running.Count; i++)
            {
                AggregateException? outcome = running[i].Exception;
                GC.KeepAlive(outcome);
            }
        }

        /// <summary>Splits the verdicts into survivors, refuted, weakened and untestable, keeping input order.</summary>
        /// <typeparam name="TFinding">The finding type.</typeparam>
        /// <param name="results">One verdict per finding.</param>
        /// <returns>The grouped result.</returns>
        /// <exception cref="InvalidOperationException">A finding has no verdict.</exception>
        private static FindThenRefuteResult<TFinding> Partition<TFinding>(VerifiedFinding<TFinding>?[] results)
            where TFinding : Finding
        {
            List<VerifiedFinding<TFinding>> survivors = new List<VerifiedFinding<TFinding>>();
            List<VerifiedFinding<TFinding>> refuted = new List<VerifiedFinding<TFinding>>();
            List<VerifiedFinding<TFinding>> weakened = new List<VerifiedFinding<TFinding>>();
            List<VerifiedFinding<TFinding>> untestable = new List<VerifiedFinding<TFinding>>();
            for (int i = 0; i < results.Length; i++)
            {
                VerifiedFinding<TFinding>? result = results[i];
                if (result == null)
                {
                    throw new InvalidOperationException("Finding " + i + " has no verdict after the run.");
                }

                switch (result.Verdict)
                {
                    case RefutationVerdict.Survived:
                        survivors.Add(result);
                        break;
                    case RefutationVerdict.Refuted:
                        refuted.Add(result);
                        break;
                    case RefutationVerdict.Weakened:
                        weakened.Add(result);
                        break;
                    default:
                        untestable.Add(result);
                        break;
                }
            }

            return new FindThenRefuteResult<TFinding>(
                survivors.AsReadOnly(), refuted.AsReadOnly(), weakened.AsReadOnly(), untestable.AsReadOnly());
        }

        /// <summary>Refutes the statistical findings whose null hypothesis is not rejected, so they never reach the refuter.</summary>
        /// <typeparam name="TFinding">The finding type.</typeparam>
        /// <param name="findings">The candidate findings.</param>
        /// <param name="results">Receives the refuted verdicts at their input positions.</param>
        /// <exception cref="ArgumentException">The statistical findings do not share one alpha.</exception>
        private static void ScreenStatistical<TFinding>(IReadOnlyList<TFinding> findings, VerifiedFinding<TFinding>?[] results)
            where TFinding : Finding
        {
            List<int> indexes = new List<int>();
            List<double> pValues = new List<double>();
            List<double> alphas = new List<double>();
            for (int i = 0; i < findings.Count; i++)
            {
                StatisticalTest? test = findings[i].StatisticalTest;
                if (test != null)
                {
                    if (alphas.Count > 0 && test.alpha.CompareTo(alphas[0]) != 0)
                    {
                        throw new ArgumentException(
                            "Statistical findings tested in one run must share one alpha, the false discovery rate.",
                            nameof(findings));
                    }

                    indexes.Add(i);
                    pValues.Add(test.pValue);
                    alphas.Add(test.alpha);
                }
            }

            if (indexes.Count == 0)
            {
                return;
            }

            double q = alphas[0];
            bool[] rejected = BenjaminiHochberg(pValues, q);
            string method = indexes.Count > 1 ? "after Benjamini-Hochberg at q = " + q : "at alpha = " + q;
            for (int k = 0; k < indexes.Count; k++)
            {
                if (!rejected[k])
                {
                    int index = indexes[k];
                    results[index] = new VerifiedFinding<TFinding>(
                        findings[index],
                        RefutationVerdict.Refuted,
                        "null hypothesis not rejected " + method + " (p = " + pValues[k] + ")");
                }
            }
        }

        /// <summary>Rejects null arguments, null findings and out of range limits before the run starts.</summary>
        /// <typeparam name="TFinding">The finding type.</typeparam>
        /// <param name="findings">The candidate findings.</param>
        /// <param name="refuter">The refuter.</param>
        /// <param name="maxConcurrency">The concurrency limit.</param>
        /// <param name="maxAuxiliaryRescues">The rescue limit.</param>
        /// <param name="onRefuterError">The error callback.</param>
        private static void Validate<TFinding>(
            IReadOnlyList<TFinding> findings,
            IRefuter<TFinding> refuter,
            int maxConcurrency,
            int maxAuxiliaryRescues,
            Action<TFinding, Exception> onRefuterError)
            where TFinding : Finding
        {
            if (findings == null)
            {
                throw new ArgumentNullException(nameof(findings));
            }

            if (refuter == null)
            {
                throw new ArgumentNullException(nameof(refuter));
            }

            if (onRefuterError == null)
            {
                throw new ArgumentNullException(nameof(onRefuterError));
            }

            if (maxConcurrency < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maxConcurrency), "maxConcurrency must be at least 1, but it is " + maxConcurrency + ".");
            }

            if (maxAuxiliaryRescues < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maxAuxiliaryRescues),
                    "maxAuxiliaryRescues must be at least 0, but it is " + maxAuxiliaryRescues + ".");
            }

            for (int i = 0; i < findings.Count; i++)
            {
                if (findings[i] == null)
                {
                    throw new ArgumentNullException(nameof(findings), "Finding " + i + " is null.");
                }
            }
        }

        /// <summary>
        /// The shared state of one run: the refuter, the concurrency slots and the result array each refutation writes
        /// its own index of.
        /// </summary>
        /// <typeparam name="TFinding">The finding type.</typeparam>
        private sealed class RefutationRun<TFinding>
            where TFinding : Finding
        {
            private readonly int maxAuxiliaryRescues;
            private readonly CancellationTokenSource linked;
            private readonly Action<TFinding, Exception> onRefuterError;
            private readonly IRefuter<TFinding> refuter;
            private readonly VerifiedFinding<TFinding>?[] results;

            /// <summary>Creates the shared state and its concurrency slots.</summary>
            /// <param name="refuter">The independent refuter.</param>
            /// <param name="maxConcurrency">The most refutations running at once.</param>
            /// <param name="maxAuxiliaryRescues">The most auxiliary-only rescues per finding.</param>
            /// <param name="onRefuterError">Called when the refuter throws.</param>
            /// <param name="results">The verdict array to write.</param>
            /// <param name="linked">The cancellation source of the run.</param>
            internal RefutationRun(
                IRefuter<TFinding> refuter,
                int maxConcurrency,
                int maxAuxiliaryRescues,
                Action<TFinding, Exception> onRefuterError,
                VerifiedFinding<TFinding>?[] results,
                CancellationTokenSource linked)
            {
                this.refuter = refuter;
                this.maxAuxiliaryRescues = maxAuxiliaryRescues;
                this.onRefuterError = onRefuterError;
                this.results = results;
                this.linked = linked;

                // Not disposed on purpose: its wait handle is never created, and a refutation still running when the
                // token is cancelled releases its slot after RunAsync has already thrown.
                Slots = new SemaphoreSlim(maxConcurrency, maxConcurrency);
            }

            /// <summary>Gets the concurrency slots; the caller takes one before each refutation starts.</summary>
            internal SemaphoreSlim Slots { get; }

            /// <summary>
            /// Refutes one finding, records its verdict at its index and gives its slot back. A refuter that throws makes
            /// the finding untestable and is reported to the consumer's callback; cancellation is rethrown.
            /// </summary>
            /// <param name="finding">The finding.</param>
            /// <param name="index">Its input index.</param>
            internal async Task RefuteOneAsync(TFinding finding, int index)
            {
                try
                {
                    RefutationResult? answer = await refuter.RefuteAsync(finding, linked.Token).ConfigureAwait(false);
                    results[index] = Judge(finding, answer, maxAuxiliaryRescues);
                }
                catch (OperationCanceledException) when (linked.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception error) when (error.GetType() != typeof(OutOfMemoryException))
                {
                    onRefuterError(finding, error);
                    results[index] = new VerifiedFinding<TFinding>(finding, RefutationVerdict.Untestable, error.Message)
                    {
                        Error = error
                    };
                }
                finally
                {
                    Slots.Release();
                }
            }

            /// <summary>Turns a refuter's answer into a verdict; a missing result, argument or verdict is untestable.</summary>
            /// <param name="finding">The finding.</param>
            /// <param name="answer">The refuter's answer, or null.</param>
            /// <param name="maxAuxiliaryRescues">The rescue limit.</param>
            /// <returns>The finding with its verdict.</returns>
            private static VerifiedFinding<TFinding> Judge(TFinding finding, RefutationResult? answer, int maxAuxiliaryRescues)
            {
                if (answer == null)
                {
                    return new VerifiedFinding<TFinding>(finding, RefutationVerdict.Untestable, "refuter gave no result");
                }

                if (string.IsNullOrWhiteSpace(answer.Argument))
                {
                    return new VerifiedFinding<TFinding>(finding, RefutationVerdict.Untestable, "refuter gave no argument");
                }

                switch (answer.Verdict)
                {
                    case RefutationVerdict.Survived:
                    case RefutationVerdict.Refuted:
                    case RefutationVerdict.Untestable:
                        return new VerifiedFinding<TFinding>(finding, answer.Verdict, answer.Argument);
                    case RefutationVerdict.Weakened:
                        return JudgeWeakened(finding, answer, maxAuxiliaryRescues);
                    default:
                        return new VerifiedFinding<TFinding>(
                            finding, RefutationVerdict.Untestable, "refuter gave no verdict: " + answer.Argument);
                }
            }

            /// <summary>
            /// Accepts a weakened verdict only when it names a listed auxiliary, and refutes a finding rescued that way too often.
            /// </summary>
            /// <param name="finding">The finding.</param>
            /// <param name="answer">The weakened answer.</param>
            /// <param name="maxAuxiliaryRescues">The rescue limit.</param>
            /// <returns>The finding with its verdict.</returns>
            private static VerifiedFinding<TFinding> JudgeWeakened(TFinding finding, RefutationResult answer, int maxAuxiliaryRescues)
            {
                bool listed = false;
                for (int i = 0; i < finding.Auxiliaries.Count; i++)
                {
                    if (string.Equals(finding.Auxiliaries[i], answer.BrokenAuxiliary, StringComparison.Ordinal))
                    {
                        listed = true;
                    }
                }

                if (!listed)
                {
                    return new VerifiedFinding<TFinding>(
                        finding,
                        RefutationVerdict.Untestable,
                        "refuter answered Weakened without naming an auxiliary the finding lists: " + answer.Argument);
                }

                int rescues = finding.AddAuxiliaryRescue();
                string argument = "auxiliary '" + answer.BrokenAuxiliary + "' broke: " + answer.Argument;
                if (rescues > maxAuxiliaryRescues)
                {
                    return new VerifiedFinding<TFinding>(
                        finding,
                        RefutationVerdict.Refuted,
                        "rescued by auxiliaries " + rescues + " times, more than " + maxAuxiliaryRescues + "; " + argument);
                }

                return new VerifiedFinding<TFinding>(finding, RefutationVerdict.Weakened, argument);
            }
        }
    }
}
