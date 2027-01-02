// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Pipelines.Tests
{
    /// <summary>
    /// Proves <see cref="PipelineBuilder{TIn, TCurrent}"/> rejects invalid stage ids and null delegates when a
    /// stage is added.
    /// </summary>
    public class PipelineBuilderTests
    {

        private const string AaDuplicateLiteral1 = "stageId";

        /// <summary>
        /// Proves an asynchronous stage with an already used stage id throws ArgumentException naming the stage id
        /// parameter.
        /// </summary>
        [Fact]
        public void ThenAsync_DuplicateStageId_Throws()
        {
            PipelineBuilder<string, string> builder = Pipeline.Start<string>()
                .ThenAsync("s1", (value, context, cancellationToken) =>
                    new ValueTask<StageResult<string>>(StageResult<string>.Continue(value)));

            ArgumentException exception = Assert.Throws<ArgumentException>(
                () => builder.ThenAsync("s1", (value, context, cancellationToken) =>
                    new ValueTask<StageResult<string>>(StageResult<string>.Continue(value))));

            Assert.Equal(AaDuplicateLiteral1, exception.ParamName);
        }

        /// <summary>
        /// Proves a null asynchronous stage delegate throws ArgumentNullException and a null stage id throws
        /// ArgumentNullException.
        /// </summary>
        [Fact]
        public void ThenAsync_NullDelegate_Throws()
        {
            ArgumentNullException delegateException = Assert.Throws<ArgumentNullException>(
                () => Pipeline.Start<string>().ThenAsync(
                    "s1",
                    (Func<string, StageContext, CancellationToken, ValueTask<StageResult<string>>>)null!));
            ArgumentNullException idException = Assert.Throws<ArgumentNullException>(
                () => Pipeline.Start<string>().Then(null!, (value, context) => StageResult<string>.Continue(value)));

            Assert.Equal("stage", delegateException.ParamName);
            Assert.Equal(AaDuplicateLiteral1, idException.ParamName);
        }

        /// <summary>
        /// Proves a white-space stage id throws ArgumentException naming the stage id parameter.
        /// </summary>
        [Fact]
        public void Then_BlankStageId_Throws()
        {
            ArgumentException exception = Assert.Throws<ArgumentException>(
                () => Pipeline.Start<string>().Then(" ", (value, context) => StageResult<string>.Continue(value)));

            Assert.Equal(AaDuplicateLiteral1, exception.ParamName);
        }
        /// <summary>
        /// Proves adding a stage whose id is already used throws ArgumentException and leaves the original builder
        /// unchanged.
        /// </summary>
        [Fact]
        public void Then_DuplicateStageId_Throws()
        {
            PipelineBuilder<string, string> builder = Pipeline.Start<string>()
                .Then("s1", (value, context) => StageResult<string>.Continue(value));

            ArgumentException exception = Assert.Throws<ArgumentException>(
                () => builder.Then("s1", (value, context) => StageResult<string>.Continue(value)));

            Assert.Contains("s1", exception.Message, StringComparison.Ordinal);
            Assert.Single(builder.Build().StageIds);
        }

        /// <summary>
        /// Proves a null stage delegate throws ArgumentNullException naming the stage parameter.
        /// </summary>
        [Fact]
        public void Then_NullDelegate_Throws()
        {
            ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
                () => Pipeline.Start<string>().Then("s1", (Func<string, StageContext, StageResult<string>>)null!));

            Assert.Equal("stage", exception.ParamName);
        }
    }
}
