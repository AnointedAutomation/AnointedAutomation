// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Algorithms.Hashing;
using Xunit;

namespace AnointedAutomation.Algorithms.Tests
{
    /// <summary>
    /// Unit tests for the stable bucket algorithm: a subject key lands in the same bucket across runs, and invalid
    /// inputs are refused.
    /// </summary>
    public class StableBucketTests
    {
        /// <summary>
        /// Proves that fixed salt and key pairs map to the pinned buckets, so a rollout stays stable across process
        /// runs and platforms.
        /// </summary>
        [Fact]
        public void Bucket_FixedVectors_MatchPinnedValues()
        {
            Assert.Equal(2198, StableBucket.Bucket("flag-a", "user-1", 10000));
            Assert.Equal(1924, StableBucket.Bucket("flag-a", "user-2", 10000));
            Assert.Equal(3885, StableBucket.Bucket("flag-b", "user-1", 10000));
        }

        /// <summary>
        /// Proves that a bucket count outside 1 to 1 000 000, or a blank salt or key, throws instead of bucketing.
        /// </summary>
        [Fact]
        public void Bucket_InvalidInput_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => StableBucket.Bucket("flag-a", "user-1", 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => StableBucket.Bucket("flag-a", "user-1", 1000001));
            Assert.Throws<ArgumentNullException>(() => StableBucket.Bucket(null!, "user-1", 10000));
            Assert.Throws<ArgumentNullException>(() => StableBucket.Bucket("flag-a", null!, 10000));
            Assert.Throws<ArgumentException>(() => StableBucket.Bucket(" ", "user-1", 10000));
            Assert.Throws<ArgumentException>(() => StableBucket.Bucket("flag-a", " ", 10000));
        }
    }
}
