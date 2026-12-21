// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Pipelines.Tests
{
    /// <summary>
    /// Proves <see cref="Pipeline{TIn, TOut}.RunAsync"/> runs stages in order, reports every outcome with the
    /// responsible stage, cancels before and between stages, and keeps concurrent runs separate.
    /// </summary>
    public class PipelineTests
    {

        /// <summary>
        /// Proves a token canceled before the run returns Canceled naming stage 1 and no stage runs.
        /// </summary>
        [Fact]
        public async Task Run_CanceledBeforeStart_NoStageRuns()
        {
            int runs = 0;
            Pipeline<int, int> pipeline = Pipeline.Start<int>()
                .Then("s1", (value, context) =>
                {
                    runs++;
                    return StageResult<int>.Continue(value);
                })
                .Build();
            using CancellationTokenSource source = new CancellationTokenSource();
            await source.CancelAsync();

            PipelineResult<int> result = await pipeline.RunAsync(1, source.Token);

            Assert.Equal(PipelineOutcome.Canceled, result.Outcome);
            Assert.Equal("s1", result.StageId);
            Assert.Equal("canceled", result.Reason);
            Assert.Null(result.Exception);
            Assert.Equal(0, runs);
            Assert.False(string.IsNullOrWhiteSpace(result.RunId));
        }

        /// <summary>
        /// Proves a stage that cancels the token stops the run before the next stage, naming stage 2, and that
        /// stage 2 never runs.
        /// </summary>
        [Fact]
        public async Task Run_CanceledBetweenStages_ReturnsCanceledAtNextStage()
        {
            int stage2Runs = 0;
            using CancellationTokenSource source = new CancellationTokenSource();
            Pipeline<int, int> pipeline = Pipeline.Start<int>()
                .Then("s1", (value, context) =>
                {
                    source.Cancel();
                    return StageResult<int>.Continue(value);
                })
                .Then("s2", (value, context) =>
                {
                    stage2Runs++;
                    return StageResult<int>.Continue(value);
                })
                .Build();

            PipelineResult<int> result = await pipeline.RunAsync(1, source.Token);

            Assert.Equal(PipelineOutcome.Canceled, result.Outcome);
            Assert.Equal("s2", result.StageId);
            Assert.Equal(0, stage2Runs);
        }

        /// <summary>
        /// Proves 50 concurrent runs each get their own context: each run captures its input in its items
        /// around a yield, reads it back unchanged, and every run id is distinct.
        /// </summary>
        [Fact]
        public async Task Run_Concurrent_SeparateContexts()
        {
            Pipeline<int, int> pipeline = Pipeline.Start<int>()
                .ThenAsync("s1", async (value, context, cancellationToken) =>
                {
                    context.Items["input"] = value;
                    await Task.Yield();
                    object stored = context.Items["input"];
                    int readBack = (int)stored;
                    return StageResult<int>.Continue(readBack);
                })
                .Build();

            Task<PipelineResult<int>>[] tasks = new Task<PipelineResult<int>>[50];
            for (int index = 0; index < tasks.Length; index++)
            {
                tasks[index] = pipeline.RunAsync(index, CancellationToken.None).AsTask();
            }

            PipelineResult<int>[] results = await Task.WhenAll(tasks);

            HashSet<string> runIds = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < results.Length; index++)
            {
                Assert.Equal(PipelineOutcome.Succeeded, results[index].Outcome);
                Assert.Equal(index, results[index].Value);
                Assert.True(runIds.Add(results[index].RunId));
            }

            Assert.Equal(50, runIds.Count);
        }
        /// <summary>
        /// Proves an empty same-type pipeline succeeds and returns the input value unchanged.
        /// </summary>
        [Fact]
        public async Task Run_Empty_ReturnsInput()
        {
            Pipeline<int, int> pipeline = Pipeline.Start<int>().Build();

            PipelineResult<int> result = await pipeline.RunAsync(42, CancellationToken.None);

            Assert.Equal(PipelineOutcome.Succeeded, result.Outcome);
            Assert.Equal(42, result.Value);
            Assert.Null(result.StageId);
            Assert.Null(result.Reason);
            Assert.Null(result.Exception);
            Assert.False(string.IsNullOrWhiteSpace(result.RunId));
            Assert.Empty(pipeline.StageIds);
        }

        /// <summary>
        /// Proves a fail in stage 2 returns Failed with the stage id and reason and no exception.
        /// </summary>
        [Fact]
        public async Task Run_Fail_ReportsStageAndReason()
        {
            Pipeline<int, int> pipeline = Pipeline.Start<int>()
                .Then("s1", (value, context) => StageResult<int>.Continue(value + 1))
                .Then("s2", (value, context) => StageResult<int>.Fail("bad value"))
                .Build();

            PipelineResult<int> result = await pipeline.RunAsync(1, CancellationToken.None);

            Assert.Equal(PipelineOutcome.Failed, result.Outcome);
            Assert.Equal("s2", result.StageId);
            Assert.Equal("bad value", result.Reason);
            Assert.Null(result.Exception);
        }

        [Fact]
        public async Task Run_StageRuntimeFailure_Propagates()
        {
            OutOfMemoryException thrown = new OutOfMemoryException("synthetic runtime failure");
            Pipeline<int, int> pipeline = Pipeline.Start<int>()
                .Then<int>("s1", (value, context) =>
                {
                    throw thrown;
                })
                .Build();

            OutOfMemoryException observed = await Assert.ThrowsAsync<OutOfMemoryException>(
                () => pipeline.RunAsync(1, CancellationToken.None).AsTask());
            Assert.Same(thrown, observed);
        }

        /// <summary>
        /// Proves a stage that throws OperationCanceledException while the caller token is canceled yields
        /// Canceled with the original exception.
        /// </summary>
        [Fact]
        public async Task Run_StageThrowsOperationCanceled_ReturnsCanceled()
        {
            using CancellationTokenSource source = new CancellationTokenSource();
            OperationCanceledException thrown = new OperationCanceledException("stage canceled");
            Pipeline<int, int> pipeline = Pipeline.Start<int>()
                .Then<int>("s1", (value, context) =>
                {
                    source.Cancel();
                    throw thrown;
                })
                .Build();

            PipelineResult<int> result = await pipeline.RunAsync(1, source.Token);

            Assert.Equal(PipelineOutcome.Canceled, result.Outcome);
            Assert.Equal("s1", result.StageId);
            Assert.Same(thrown, result.Exception);
        }

        /// <summary>
        /// Proves a stage that throws yields Failed with the same exception instance and the stage id.
        /// </summary>
        [Fact]
        public async Task Run_StageThrows_PreservesExceptionInstance()
        {
            InvalidOperationException thrown = new InvalidOperationException("boom");
            Pipeline<int, int> pipeline = Pipeline.Start<int>()
                .Then<int>("s1", (value, context) =>
                {
                    throw thrown;
                })
                .Build();

            PipelineResult<int> result = await pipeline.RunAsync(1, CancellationToken.None);

            Assert.Equal(PipelineOutcome.Failed, result.Outcome);
            Assert.Equal("s1", result.StageId);
            Assert.Same(thrown, result.Exception);
            Assert.Equal("boom", result.Reason);
        }

        /// <summary>
        /// Proves a stop in stage 2 returns Stopped with stage id "s2" and stage 3 never runs.
        /// </summary>
        [Fact]
        public async Task Run_Stop_LaterStagesNotRun()
        {
            int stage3Runs = 0;
            Pipeline<int, int> pipeline = Pipeline.Start<int>()
                .Then("s1", (value, context) => StageResult<int>.Continue(value + 1))
                .Then("s2", (value, context) => StageResult<int>.Stop("stop here"))
                .Then("s3", (value, context) =>
                {
                    stage3Runs++;
                    return StageResult<int>.Continue(value + 1);
                })
                .Build();

            PipelineResult<int> result = await pipeline.RunAsync(1, CancellationToken.None);

            Assert.Equal(PipelineOutcome.Stopped, result.Outcome);
            Assert.Equal("s2", result.StageId);
            Assert.Equal("stop here", result.Reason);
            Assert.Null(result.Exception);
            Assert.Equal(0, stage3Runs);
        }

        /// <summary>
        /// Proves three stages (sync, async, sync) run in order and transform the value int to string to int.
        /// </summary>
        [Fact]
        public async Task Run_SyncAndAsyncStages_RunInOrder()
        {
            List<string> order = new List<string>();
            Pipeline<int, int> pipeline = Pipeline.Start<int>()
                .Then("s1", (value, context) =>
                {
                    order.Add("s1");
                    return StageResult<int>.Continue(value + 1);
                })
                .ThenAsync("s2", async (value, context, cancellationToken) =>
                {
                    await Task.Yield();
                    order.Add("s2");
                    return StageResult<string>.Continue(value.ToString());
                })
                .Then("s3", (value, context) =>
                {
                    order.Add("s3");
                    return StageResult<int>.Continue(int.Parse(value));
                })
                .Build();

            PipelineResult<int> result = await pipeline.RunAsync(2, CancellationToken.None);

            Assert.Equal(PipelineOutcome.Succeeded, result.Outcome);
            Assert.Equal(3, result.Value);
            Assert.Equal(new[] { "s1", "s2", "s3" }, order);
            Assert.Equal(new[] { "s1", "s2", "s3" }, pipeline.StageIds);
        }
    }
}
