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
        private const string FlagA = "flag-a";
        private const string FlagB = "flag-b";
        private const string User1 = "user-1";
        private const string User2 = "user-2";
        /// <summary>
        /// Proves that fixed salt and key pairs map to the pinned buckets, so a rollout stays stable across process
        /// runs and platforms.
        /// </summary>
        [Fact]
        public void Bucket_FixedVectors_MatchPinnedValues()
        {
            Assert.Equal(2198, StableBucket.Bucket(FlagA, User1, 10000));
            Assert.Equal(1924, StableBucket.Bucket(FlagA, User2, 10000));
            Assert.Equal(3885, StableBucket.Bucket(FlagB, User1, 10000));
        }

        /// <summary>
        /// Proves that a bucket count outside 1 to 1 000 000, or a blank salt or key, throws instead of bucketing.
        /// </summary>
        [Fact]
        public void Bucket_InvalidInput_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => StableBucket.Bucket(FlagA, User1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => StableBucket.Bucket(FlagA, User1, 1000001));
            Assert.Throws<ArgumentNullException>(() => StableBucket.Bucket(null!, User1, 10000));
            Assert.Throws<ArgumentNullException>(() => StableBucket.Bucket(FlagA, null!, 10000));
            Assert.Throws<ArgumentException>(() => StableBucket.Bucket(" ", User1, 10000));
            Assert.Throws<ArgumentException>(() => StableBucket.Bucket(FlagA, " ", 10000));
        }

        /// <summary>
        /// Proves that the valid boundaries buckets = 1 (always returns 0) and buckets = 1 000 000 are accepted and
        /// return a value in range.
        /// </summary>
        [Fact]
        public void Bucket_ValidBoundaries_Accepted()
        {
            // buckets = 1 always returns 0
            Assert.Equal(0, StableBucket.Bucket(FlagA, User1, 1));
            Assert.Equal(0, StableBucket.Bucket(FlagB, User2, 1));

            // buckets = 1 000 000 returns a value in [0, 1000000)
            int bucket = StableBucket.Bucket(FlagA, User1, 1000000);
            Assert.InRange(bucket, 0, 999999);
            bucket = StableBucket.Bucket(FlagB, User2, 1000000);
            Assert.InRange(bucket, 0, 999999);
        }
    }
}
