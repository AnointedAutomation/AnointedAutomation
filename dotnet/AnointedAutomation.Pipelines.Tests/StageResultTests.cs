// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Xunit;

namespace AnointedAutomation.Pipelines.Tests
{
    /// <summary>
    /// Proves <see cref="StageResult{T}"/> rejects a blank stop or fail reason and accepts a valid one.
    /// </summary>
    public class StageResultTests
    {

        private const string AaDuplicateLiteral1 = "reason";

        /// <summary>
        /// Proves <see cref="StageResult{T}.Fail"/> rejects a blank reason with ArgumentException.
        /// </summary>
        [Fact]
        public void Fail_BlankReason_Throws()
        {
            ArgumentException exception = Assert.Throws<ArgumentException>(() => StageResult<int>.Fail(" "));

            Assert.Equal(AaDuplicateLiteral1, exception.ParamName);
        }
        /// <summary>
        /// Proves <see cref="StageResult{T}.Stop"/> rejects a white-space reason with ArgumentException.
        /// </summary>
        [Fact]
        public void Stop_BlankReason_Throws()
        {
            ArgumentException exception = Assert.Throws<ArgumentException>(() => StageResult<int>.Stop(" "));

            Assert.Equal(AaDuplicateLiteral1, exception.ParamName);
        }

        /// <summary>
        /// Proves <see cref="StageResult{T}.Stop"/> rejects a null reason with ArgumentNullException.
        /// </summary>
        [Fact]
        public void Stop_NullReason_Throws()
        {
            ArgumentNullException exception = Assert.Throws<ArgumentNullException>(() => StageResult<int>.Stop(null!));

            Assert.Equal(AaDuplicateLiteral1, exception.ParamName);
        }
    }
}
