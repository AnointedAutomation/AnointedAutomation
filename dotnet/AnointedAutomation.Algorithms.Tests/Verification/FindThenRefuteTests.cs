// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Algorithms.Verification;
using Xunit;

namespace AnointedAutomation.Algorithms.Tests.Verification
{
    /// <summary>
    /// Unit tests for <see cref="FindThenRefute"/>: verdict partitioning, fail-closed handling of a refuter that throws or
    /// gives no argument, auxiliary rescues, locked predictions, Benjamini and Hochberg, cancellation and bounded
    /// concurrency.
    /// </summary>
    public class FindThenRefuteTests
    {
        private const string AuxBroke = "aux broke";
        private const string Evidence = "evidence";
        private const string Prediction = "prediction";
        private const string Warrant = "warrant";
        private static readonly Action<Finding, Exception> NoErrorExpected =
            (finding, error) => throw new InvalidOperationException("Unexpected refuter error for " + finding.Claim, error);

        /// <summary>
        /// Proves Benjamini and Hochberg against the worked example in their 1995 paper: 15 p-values at q = 0.05 reject
        /// exactly the four smallest.
        /// </summary>
        [Fact]
        public void BenjaminiHochberg_PaperExample_RejectsFour()
        {
            double[] p = { 0.0001, 0.0004, 0.0019, 0.0095, 0.0201, 0.0278, 0.0298, 0.0344, 0.0459, 0.3240, 0.4262, 0.5719, 0.6528, 0.7590, 1.0000 };

            bool[] rejected = FindThenRefute.BenjaminiHochberg(p, 0.05);

            for (int i = 0; i < p.Length; i++)
            {
                Assert.Equal(i < 4, rejected[i]);
            }
        }

        /// <summary>Proves the pipeline is listed in the catalog as an in-process algorithm.</summary>
        [Fact]
        public void Catalog_ListsFindThenRefute()
        {
            AlgorithmInfo? info;
            Assert.True(AlgorithmCatalog.TryFind("find-then-refute", out info));
            Assert.NotNull(info);
            Assert.True(info.inProcessOnly);
        }

        /// <summary>Proves a finding with no refutation test is rejected at construction.</summary>
        [Fact]
        public void Finding_NoRefutedIf_Throws()
        {
            Assert.Throws<ArgumentException>(() =>
                new Finding("claim", new string[0], Evidence, Warrant, Prediction, " ", null));
        }

        /// <summary>Proves an auxiliary-only break is Weakened, and repeated rescues past the limit refute it.</summary>
        [Fact]
        public async Task RunAsync_AuxiliaryOnly_IsWeakenedThenRefutedAfterRepeatedRescues()
        {
            Finding finding = Make("a");
            StubRefuter refuter = new StubRefuter(f => new RefutationResult(RefutationVerdict.Weakened, AuxBroke, "aux"));
            List<Finding> one = new List<Finding> { finding };

            FindThenRefuteResult<Finding> first =
                await FindThenRefute.RunAsync(one, refuter, 1, 1, NoErrorExpected, CancellationToken.None);
            FindThenRefuteResult<Finding> second =
                await FindThenRefute.RunAsync(one, refuter, 1, 1, NoErrorExpected, CancellationToken.None);

            Assert.Single(first.Weakened);
            Assert.Single(second.Refuted);
            Assert.Equal(2, finding.auxiliaryRescues);
        }

        /// <summary>Proves a refuter cancelled mid-run rethrows instead of being recorded as untestable.</summary>
        [Fact]
        public async Task RunAsync_CancelledDuringRefutation_Throws()
        {
            using (CancellationTokenSource source = new CancellationTokenSource())
            {
                StubRefuter refuter = new StubRefuter(f =>
                {
                    source.Cancel();
                    throw new OperationCanceledException(source.Token);
                });

                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => FindThenRefute.RunAsync(
                    new List<Finding> { Make("a") }, refuter, 1, 0, NoErrorExpected, source.Token));
            }
        }

        /// <summary>
        /// Proves that cancelling mid-run, with a refuter that throws a different error after the cancellation, never
        /// calls onRefuterError after RunAsync has ended.
        /// </summary>
        [Fact]
        public async Task RunAsync_CancelledMidRun_NoCallbackAfterEnd()
        {
            using (CancellationTokenSource source = new CancellationTokenSource())
            {
                TaskCompletionSource started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                int ended = 0;
                int lateCalls = 0;
                AsyncRefuter refuter = new AsyncRefuter(async (f, token) =>
                {
                    started.TrySetResult();
                    await Task.Delay(Timeout.Infinite, token).ContinueWith(t => { }, CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
                    await Task.Delay(100, CancellationToken.None);
                    throw new InvalidOperationException("late failure");
                });

                Task<FindThenRefuteResult<Finding>> run = FindThenRefute.RunAsync(
                    new List<Finding> { Make("a"), Make("b"), Make("c") },
                    refuter,
                    2,
                    0,
                    (f, e) =>
                    {
                        if (Volatile.Read(ref ended) == 1)
                        {
                            Interlocked.Increment(ref lateCalls);
                        }
                    },
                    source.Token);
                await started.Task;
                await source.CancelAsync();

                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);
                Volatile.Write(ref ended, 1);
                await Task.Delay(300);
                Assert.Equal(0, Volatile.Read(ref lateCalls));
            }
        }

        /// <summary>
        /// Proves that cancelling while a refutation is in flight waits for it to finish before RunAsync throws, so no
        /// callback fires after the method has returned.
        /// </summary>
        [Fact]
        public async Task RunAsync_CancelledWhileWaitingForSlot_WaitsForInFlight()
        {
            using (CancellationTokenSource source = new CancellationTokenSource())
            {
                TaskCompletionSource started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                int finished = 0;
                AsyncRefuter refuter = new AsyncRefuter(async (f, token) =>
                {
                    started.TrySetResult();
                    await Task.Delay(200, CancellationToken.None);
                    Interlocked.Increment(ref finished);
                    return new RefutationResult(RefutationVerdict.Survived, "held", null);
                });

                Task<FindThenRefuteResult<Finding>> run = FindThenRefute.RunAsync(
                    new List<Finding> { Make("a"), Make("b") }, refuter, 1, 0, NoErrorExpected, source.Token);
                await started.Task;
                await source.CancelAsync();

                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);
                Assert.Equal(1, Volatile.Read(ref finished));
            }
        }

        /// <summary>Proves a pre-cancelled token throws.</summary>
        [Fact]
        public async Task RunAsync_Cancelled_ThrowsOperationCanceled()
        {
            using (CancellationTokenSource source = new CancellationTokenSource())
            {
                await source.CancelAsync();
                StubRefuter refuter = new StubRefuter(f => new RefutationResult(RefutationVerdict.Survived, "held", null));

                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => FindThenRefute.RunAsync(
                    new List<Finding> { Make("a") }, refuter, 1, 0, NoErrorExpected, source.Token));
            }
        }

        /// <summary>Proves an answer with no argument is untestable, whatever verdict it claimed.</summary>
        [Fact]
        public async Task RunAsync_EmptyArgument_IsUndecided()
        {
            StubRefuter refuter = new StubRefuter(f => new RefutationResult(RefutationVerdict.Survived, " ", null));

            FindThenRefuteResult<Finding> result = await FindThenRefute.RunAsync(
                new List<Finding> { Make("a") }, refuter, 1, 0, NoErrorExpected, CancellationToken.None);

            Assert.Equal(RefutationVerdict.Untestable, result.Untestable[0].Verdict);
            Assert.Equal("refuter gave no argument", result.Untestable[0].Argument);
        }

        /// <summary>Proves invalid arguments fail fast.</summary>
        [Fact]
        public async Task RunAsync_MaxConcurrencyZero_Throws()
        {
            StubRefuter refuter = new StubRefuter(f => new RefutationResult(RefutationVerdict.Survived, "held", null));
            List<Finding> findings = new List<Finding> { Make("a") };

            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
                FindThenRefute.RunAsync(findings, refuter, 0, 0, NoErrorExpected, CancellationToken.None));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
                FindThenRefute.RunAsync(findings, refuter, 1, -1, NoErrorExpected, CancellationToken.None));
            await Assert.ThrowsAsync<ArgumentNullException>(() =>
                FindThenRefute.RunAsync<Finding>(null!, refuter, 1, 0, NoErrorExpected, CancellationToken.None));
            await Assert.ThrowsAsync<ArgumentNullException>(() =>
                FindThenRefute.RunAsync(findings, null!, 1, 0, NoErrorExpected, CancellationToken.None));
            await Assert.ThrowsAsync<ArgumentNullException>(() =>
                FindThenRefute.RunAsync(findings, refuter, 1, 0, null!, CancellationToken.None));
        }

        /// <summary>Proves each verdict lands in its own list, in input order.</summary>
        [Fact]
        public async Task RunAsync_MixedVerdicts_PartitionsInInputOrder()
        {
            List<Finding> findings = new List<Finding>
            {
                Make("s1"), Make("r1"), Make("u1"), Make("s2"), Make("w1"), Make("r2")
            };
            StubRefuter refuter = new StubRefuter(f =>
            {
                switch (f.Claim[0])
                {
                    case 's': return new RefutationResult(RefutationVerdict.Survived, "test ran, held", null);
                    case 'r': return new RefutationResult(RefutationVerdict.Refuted, "test ran, failed", null);
                    case 'w': return new RefutationResult(RefutationVerdict.Weakened, AuxBroke, "aux");
                    default: return new RefutationResult(RefutationVerdict.Untestable, "could not run", null);
                }
            });

            FindThenRefuteResult<Finding> result =
                await FindThenRefute.RunAsync(findings, refuter, 3, 1, NoErrorExpected, CancellationToken.None);

            Assert.Equal(new[] { "s1", "s2" }, Claims(result.Survivors));
            Assert.Equal(new[] { "r1", "r2" }, Claims(result.Refuted));
            Assert.Equal(new[] { "w1" }, Claims(result.Weakened));
            Assert.Equal(new[] { "u1" }, Claims(result.Untestable));
        }

        /// <summary>Proves no more than maxConcurrency refutations run at once.</summary>
        [Fact]
        public async Task RunAsync_NeverExceedsMaxConcurrency()
        {
            int inFlight = 0;
            int peak = 0;
            List<Finding> findings = new List<Finding>();
            for (int i = 0; i < 10; i++)
            {
                findings.Add(Make("f" + i));
            }

            AsyncRefuter refuter = new AsyncRefuter(async (f, token) =>
            {
                int now = Interlocked.Increment(ref inFlight);
                int seen;
                do
                {
                    seen = Volatile.Read(ref peak);
                }
                while (now > seen && Interlocked.CompareExchange(ref peak, now, seen) != seen);

                await Task.Delay(20, token);
                Interlocked.Decrement(ref inFlight);
                return new RefutationResult(RefutationVerdict.Survived, "held", null);
            });

            FindThenRefuteResult<Finding> result =
                await FindThenRefute.RunAsync(findings, refuter, 2, 0, NoErrorExpected, CancellationToken.None);

            Assert.Equal(10, result.Survivors.Count);
            Assert.True(peak <= 2, "peak was " + peak);
        }

        /// <summary>Proves a prediction can be revised before the run but not after the refutation starts.</summary>
        [Fact]
        public async Task RunAsync_PredictionChangedAfterStart_Throws()
        {
            Finding finding = Make("a");
            finding.RevisePrediction("revised before testing");
            InvalidOperationException? fromRefuter = null;
            StubRefuter refuter = new StubRefuter(f =>
            {
                fromRefuter = Assert.Throws<InvalidOperationException>(() => f.RevisePrediction("bent to fit"));
                return new RefutationResult(RefutationVerdict.Survived, "held", null);
            });

            await FindThenRefute.RunAsync(new List<Finding> { finding }, refuter, 1, 0, NoErrorExpected, CancellationToken.None);

            Assert.NotNull(fromRefuter);
            Assert.True(finding.isPredictionLocked);
            Assert.Equal("revised before testing", finding.Prediction);
            Assert.Throws<InvalidOperationException>(() => finding.RevisePrediction("after"));
        }

        /// <summary>Proves a refuter that refutes everything leaves no survivors.</summary>
        [Fact]
        public async Task RunAsync_RefuterRefutesAll_ReturnsNoSurvivors()
        {
            List<Finding> findings = new List<Finding> { Make("a"), Make("b"), Make("c") };
            StubRefuter refuter = new StubRefuter(f => new RefutationResult(RefutationVerdict.Refuted, "innocent", null));

            FindThenRefuteResult<Finding> result =
                await FindThenRefute.RunAsync(findings, refuter, 2, 0, NoErrorExpected, CancellationToken.None);

            Assert.Empty(result.Survivors);
            Assert.Equal(3, result.Refuted.Count);
        }

        /// <summary>Proves a refuter that throws makes that finding untestable and reports it to the callback.</summary>
        [Fact]
        public async Task RunAsync_RefuterThrows_FindingIsUndecidedAndCallbackCalled()
        {
            Finding bad = Make("bad");
            List<Finding> findings = new List<Finding> { Make("ok"), bad };
            StubRefuter refuter = new StubRefuter(f =>
            {
                if (ReferenceEquals(f, bad))
                {
                    throw new InvalidOperationException("boom");
                }

                return new RefutationResult(RefutationVerdict.Survived, "held", null);
            });
            List<Finding> reported = new List<Finding>();

            FindThenRefuteResult<Finding> result = await FindThenRefute.RunAsync(
                findings, refuter, 1, 0, (f, e) => reported.Add(f), CancellationToken.None);

            Assert.Single(result.Untestable);
            Assert.Equal("boom", result.Untestable[0].Argument);
            Assert.Single(reported);
            Assert.Same(bad, reported[0]);
            Assert.Single(result.Survivors);
        }

        /// <summary>
        /// Proves that a TaskCanceledException from a refuter when nobody cancelled the run (an HttpClient timeout) makes
        /// only that finding untestable, reported to onRefuterError, while the rest finish.
        /// </summary>
        [Fact]
        public async Task RunAsync_RefuterTimesOutWithoutCancellation_FindingIsUntestable()
        {
            Finding slow = Make("slow");
            StubRefuter refuter = new StubRefuter(f =>
            {
                if (ReferenceEquals(f, slow))
                {
                    throw new TaskCanceledException("timeout");
                }

                return new RefutationResult(RefutationVerdict.Survived, "held", null);
            });
            List<Finding> reported = new List<Finding>();

            FindThenRefuteResult<Finding> result = await FindThenRefute.RunAsync(
                new List<Finding> { Make("a"), slow, Make("b") }, refuter, 2, 0, (f, e) => reported.Add(f), CancellationToken.None);

            Assert.Equal(new[] { "slow" }, Claims(result.Untestable));
            Assert.Equal(new[] { "a", "b" }, Claims(result.Survivors));
            Assert.Single(reported);
            Assert.Same(slow, reported[0]);
        }

        /// <summary>Proves statistical findings with different alphas in one run are refused.</summary>
        [Fact]
        public async Task RunAsync_StatisticalFindingsMixedAlpha_Throws()
        {
            Finding other = new Finding(
                "x", new string[0], "e", "w", "p", "r", new StatisticalTest("no effect", 0.01, 0.001));
            StubRefuter refuter = new StubRefuter(f => new RefutationResult(RefutationVerdict.Survived, "held", null));

            await Assert.ThrowsAsync<ArgumentException>(() => FindThenRefute.RunAsync(
                new List<Finding> { Stat("a", 0.01), other }, refuter, 1, 0, NoErrorExpected, CancellationToken.None));
        }

        /// <summary>
        /// Proves statistical findings in one run are screened with Benjamini and Hochberg before the refuter: the
        /// non-discoveries are refuted and never sent to the refuter.
        /// </summary>
        [Fact]
        public async Task RunAsync_StatisticalFindings_AppliesFalseDiscoveryControl()
        {
            // Alone, 0.03 would pass alpha 0.05; with three tests BH needs p(1) <= 0.0167, p(2) <= 0.0333, p(3) <= 0.05.
            List<Finding> findings = new List<Finding>
            {
                Stat("p01", 0.01), Stat("p04", 0.04), Stat("p20", 0.20)
            };
            List<string> sent = new List<string>();
            StubRefuter refuter = new StubRefuter(f =>
            {
                lock (sent)
                {
                    sent.Add(f.Claim);
                }

                return new RefutationResult(RefutationVerdict.Survived, "held", null);
            });

            FindThenRefuteResult<Finding> result =
                await FindThenRefute.RunAsync(findings, refuter, 1, 0, NoErrorExpected, CancellationToken.None);

            Assert.Equal(new[] { "p01" }, Claims(result.Survivors));
            Assert.Equal(new[] { "p04", "p20" }, Claims(result.Refuted));
            Assert.Equal(new[] { "p01" }, sent.ToArray());
        }

        /// <summary>Proves a refuter answering Unknown is untestable, never a survivor.</summary>
        [Fact]
        public async Task RunAsync_UnknownVerdict_IsUntestable()
        {
            StubRefuter refuter = new StubRefuter(f => new RefutationResult(RefutationVerdict.Unknown, "no idea", null));

            FindThenRefuteResult<Finding> result = await FindThenRefute.RunAsync(
                new List<Finding> { Make("a") }, refuter, 1, 0, NoErrorExpected, CancellationToken.None);

            Assert.Single(result.Untestable);
            Assert.Empty(result.Survivors);
        }

        /// <summary>Proves Weakened naming an auxiliary the finding does not list is untestable.</summary>
        [Fact]
        public async Task RunAsync_WeakenedUnknownAuxiliary_IsUntestable()
        {
            StubRefuter refuter = new StubRefuter(f => new RefutationResult(RefutationVerdict.Weakened, AuxBroke, "other"));

            FindThenRefuteResult<Finding> result = await FindThenRefute.RunAsync(
                new List<Finding> { Make("a") }, refuter, 1, 5, NoErrorExpected, CancellationToken.None);

            Assert.Single(result.Untestable);
        }

        private static string[] Claims(IReadOnlyList<VerifiedFinding<Finding>> list)
        {
            string[] claims = new string[list.Count];
            for (int i = 0; i < list.Count; i++)
            {
                claims[i] = list[i].Finding.Claim;
            }

            return claims;
        }

        private static Finding Make(string claim)
        {
            return new Finding(claim, new[] { "aux" }, Evidence, Warrant, Prediction, "refuted if", null);
        }

        private static Finding Stat(string claim, double pValue)
        {
            return new Finding(
                claim, new string[0], Evidence, Warrant, Prediction, "refuted if",
                new StatisticalTest("no anomaly", 0.05, pValue));
        }

        private sealed class AsyncRefuter : IRefuter<Finding>
        {
            private readonly Func<Finding, CancellationToken, Task<RefutationResult>> answer;

            internal AsyncRefuter(Func<Finding, CancellationToken, Task<RefutationResult>> answer)
            {
                this.answer = answer;
            }

            public Task<RefutationResult> RefuteAsync(Finding finding, CancellationToken cancellationToken)
            {
                return answer(finding, cancellationToken);
            }
        }

        private sealed class StubRefuter : IRefuter<Finding>
        {
            private readonly Func<Finding, RefutationResult> answer;

            internal StubRefuter(Func<Finding, RefutationResult> answer)
            {
                this.answer = answer;
            }

            public Task<RefutationResult> RefuteAsync(Finding finding, CancellationToken cancellationToken)
            {
                return Task.FromResult(answer(finding));
            }
        }
    }
}
