// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Xunit;

namespace AnointedAutomation.Ownership.Tests
{
    /// <summary>
    /// Unit tests for scoped read and write leases on <see cref="Owner{T}"/>: overlapping shared leases, one
    /// exclusive lease, stale-handle invalidation and rejection of move and release while a lease is live.
    /// </summary>
    public class LeaseTests
    {
        /// <summary>
        /// Proves that two overlapping shared read leases can both read their projections at the same time.
        /// </summary>
        [Fact]
        public void TwoReadLeases_Overlap_BothReadable()
        {
            object payload = new object();
            Owner<object> owner = Owner<object>.Create(() => payload, value => { });

            using (ReadLease<string> first = owner.BorrowRead(value => "first"))
            using (ReadLease<string> second = owner.BorrowRead(value => "second"))
            {
                Assert.Equal("first", first.Value);
                Assert.Equal("second", second.Value);
                Assert.True(first.IsActive);
                Assert.True(second.IsActive);
            }
        }

        /// <summary>
        /// Proves that <see cref="Owner{T}.BorrowWrite"/> throws <see cref="OwnershipViolationException"/>
        /// with <see cref="OwnershipResult.SharedLeaseActive"/> while a shared read lease is open.
        /// </summary>
        [Fact]
        public void BorrowWrite_WhileRead_ThrowsSharedLeaseActive()
        {
            Owner<object> owner = Owner<object>.Create(() => new object(), value => { });

            using (ReadLease<object> read = owner.BorrowRead(value => value))
            {
                OwnershipViolationException error = Assert.Throws<OwnershipViolationException>(() => owner.BorrowWrite());
                Assert.Equal(OwnershipResult.SharedLeaseActive, error.Result);
                Assert.True(read.IsActive);
            }
        }

        /// <summary>
        /// Proves that <see cref="Owner{T}.BorrowRead{TView}"/> throws <see cref="OwnershipViolationException"/>
        /// with <see cref="OwnershipResult.ExclusiveLeaseActive"/> while an exclusive write lease is open.
        /// </summary>
        [Fact]
        public void BorrowRead_WhileWrite_ThrowsExclusiveLeaseActive()
        {
            Owner<object> owner = Owner<object>.Create(() => new object(), value => { });

            using (WriteLease<object> write = owner.BorrowWrite())
            {
                OwnershipViolationException error = Assert.Throws<OwnershipViolationException>(() => owner.BorrowRead(value => value));
                Assert.Equal(OwnershipResult.ExclusiveLeaseActive, error.Result);
                Assert.True(write.IsActive);
            }
        }

        /// <summary>
        /// Proves that a write lease can be disposed and then another write lease opened on the same live owner.
        /// </summary>
        [Fact]
        public void SequentialWrites_AfterDispose_Succeed()
        {
            object payload = new object();
            Owner<object> owner = Owner<object>.Create(() => payload, value => { });

            using (WriteLease<object> first = owner.BorrowWrite())
            {
                Assert.Same(payload, first.Value);
            }

            using (WriteLease<object> second = owner.BorrowWrite())
            {
                Assert.Same(payload, second.Value);
                Assert.True(second.IsActive);
            }
        }

        /// <summary>
        /// Proves that <see cref="Owner{T}.Move"/> throws while a lease is live and leaves the owner live.
        /// </summary>
        [Fact]
        public void Move_DuringLease_Throws_AndOwnerStillLive()
        {
            object payload = new object();
            Owner<object> owner = Owner<object>.Create(() => payload, value => { });

            using (WriteLease<object> write = owner.BorrowWrite())
            {
                OwnershipViolationException error = Assert.Throws<OwnershipViolationException>(() => owner.Move());
                Assert.Equal(OwnershipResult.ExclusiveLeaseActive, error.Result);
                Assert.True(owner.IsLive);
                Assert.Same(payload, owner.Value);
            }
        }

        /// <summary>
        /// Proves that <see cref="Owner{T}.Dispose"/> throws while a lease is live, that the release action does
        /// not run and that the owner stays live.
        /// </summary>
        [Fact]
        public void Dispose_DuringLease_Throws_ReleaseNotRun()
        {
            int releases = 0;
            Owner<object> owner = Owner<object>.Create(() => new object(), value => releases++);

            using (ReadLease<object> read = owner.BorrowRead(value => value))
            {
                OwnershipViolationException error = Assert.Throws<OwnershipViolationException>(() => owner.Dispose());
                Assert.Equal(OwnershipResult.SharedLeaseActive, error.Result);
                Assert.Equal(0, releases);
                Assert.True(owner.IsLive);
            }

            Assert.Equal(0, releases);
            Assert.True(owner.IsLive);
        }

        /// <summary>
        /// Proves that a lease opened inside a helper and returned from within a `using` block is released before
        /// the helper returns, so a later write lease succeeds.
        /// </summary>
        [Fact]
        public void EarlyReturn_UsingBlock_ReleasesLease()
        {
            Owner<object> owner = Owner<object>.Create(() => new object(), value => { });

            bool released = EarlyReturnHelper(owner);

            Assert.True(released);
            using (WriteLease<object> write = owner.BorrowWrite())
            {
                Assert.True(write.IsActive);
            }
        }

        /// <summary>
        /// Proves that disposing a lease twice throws <see cref="OwnershipViolationException"/>
        /// with <see cref="OwnershipResult.LeaseReleased"/>.
        /// </summary>
        [Fact]
        public void LeaseDispose_Twice_ThrowsLeaseReleased()
        {
            Owner<object> owner = Owner<object>.Create(() => new object(), value => { });
            ReadLease<object> lease = owner.BorrowRead(value => value);

            lease.Dispose();

            OwnershipViolationException error = Assert.Throws<OwnershipViolationException>(() => lease.Dispose());
            Assert.Equal(OwnershipResult.LeaseReleased, error.Result);
        }

        /// <summary>
        /// Proves that reading <see cref="ReadLease{TView}.Value"/> after the lease was disposed throws
        /// <see cref="OwnershipViolationException"/> with <see cref="OwnershipResult.LeaseReleased"/>.
        /// </summary>
        [Fact]
        public void Value_AfterLeaseDispose_ThrowsLeaseReleased()
        {
            Owner<object> owner = Owner<object>.Create(() => new object(), value => value);
            ReadLease<object> lease = owner.BorrowRead(value => value);

            lease.Dispose();

            OwnershipViolationException error = Assert.Throws<OwnershipViolationException>(() => lease.Value);
            Assert.Equal(OwnershipResult.LeaseReleased, error.Result);
        }

        private static bool EarlyReturnHelper(Owner<object> owner)
        {
            using (ReadLease<object> lease = owner.BorrowRead(value => value))
            {
                Assert.True(lease.IsActive);
                return true;
            }
        }
    }
}
