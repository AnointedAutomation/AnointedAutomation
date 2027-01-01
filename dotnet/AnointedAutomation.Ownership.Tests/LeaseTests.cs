// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Xunit;

namespace AnointedAutomation.Ownership.Tests
{
    /// <summary>
    /// Unit tests for the scoped read and write leases: overlapping shared leases, one exclusive lease, refusal of
    /// move and release during a lease, stale and released lease handles, and early return through a using block.
    /// </summary>
    public class LeaseTests
    {
        /// <summary>
        /// Proves that a read lease is refused with ExclusiveLeaseActive while a write lease is open.
        /// </summary>
        [Fact]
        public void BorrowRead_WhileWrite_ThrowsExclusiveLeaseActive()
        {
            using Owner<Payload> owner = Owner<Payload>.Create(() => new Payload("alpha"), value => { });
            using WriteLease<Payload> lease = owner.BorrowWrite();

            OwnershipViolationException error = Assert.Throws<OwnershipViolationException>(
                () => owner.BorrowRead(value => value.Name));

            Assert.Equal(OwnershipResult.ExclusiveLeaseActive, error.Result);
        }

        /// <summary>
        /// Proves that a write lease is refused with SharedLeaseActive while a read lease is open.
        /// </summary>
        [Fact]
        public void BorrowWrite_WhileRead_ThrowsSharedLeaseActive()
        {
            using Owner<Payload> owner = Owner<Payload>.Create(() => new Payload("alpha"), value => { });
            using ReadLease<string> lease = owner.BorrowRead(value => value.Name);

            OwnershipViolationException error = Assert.Throws<OwnershipViolationException>(() => owner.BorrowWrite());

            Assert.Equal(OwnershipResult.SharedLeaseActive, error.Result);
        }

        /// <summary>
        /// Proves that Dispose is refused while a lease is open and the release action does not run.
        /// </summary>
        [Fact]
        public void Dispose_DuringLease_Throws_ReleaseNotRun()
        {
            int releases = 0;
            using Owner<Payload> owner = Owner<Payload>.Create(() => new Payload("alpha"), value => releases++);
            using ReadLease<string> lease = owner.BorrowRead(value => value.Name);

            OwnershipViolationException error = Assert.Throws<OwnershipViolationException>(() => owner.Dispose());

            Assert.Equal(OwnershipResult.SharedLeaseActive, error.Result);
            Assert.Equal(0, releases);
        }

        /// <summary>
        /// Proves that a lease inside a using block is disposed on early return, so a write lease then succeeds.
        /// </summary>
        [Fact]
        public void EarlyReturn_UsingBlock_ReleasesLease()
        {
            using Owner<Payload> owner = Owner<Payload>.Create(() => new Payload("alpha"), value => { });

            string name = ReadAndReturn(owner);

            Assert.Equal("alpha", name);
            using WriteLease<Payload> write = owner.BorrowWrite();
            Assert.True(write.IsActive);
        }

        /// <summary>
        /// Proves that a second Dispose of a lease throws LeaseReleased.
        /// </summary>
        [Fact]
        public void LeaseDispose_Twice_ThrowsLeaseReleased()
        {
            using Owner<Payload> owner = Owner<Payload>.Create(() => new Payload("alpha"), value => { });
            ReadLease<string> lease = owner.BorrowRead(value => value.Name);
            lease.Dispose();

            OwnershipViolationException error = Assert.Throws<OwnershipViolationException>(() => lease.Dispose());

            Assert.Equal(OwnershipResult.LeaseReleased, error.Result);
        }

        /// <summary>
        /// Proves that Move is refused with the lease result while a lease is open and the owner stays live.
        /// </summary>
        [Fact]
        public void Move_DuringLease_Throws_AndOwnerStillLive()
        {
            using Owner<Payload> owner = Owner<Payload>.Create(() => new Payload("alpha"), value => { });
            using ReadLease<string> lease = owner.BorrowRead(value => value.Name);

            OwnershipViolationException error = Assert.Throws<OwnershipViolationException>(() => owner.Move());

            Assert.Equal(OwnershipResult.SharedLeaseActive, error.Result);
            Assert.True(owner.IsLive);
        }

        /// <summary>
        /// Proves that sequential write leases succeed after each earlier lease is disposed.
        /// </summary>
        [Fact]
        public void SequentialWrites_AfterDispose_Succeed()
        {
            using Owner<Payload> owner = Owner<Payload>.Create(() => new Payload("alpha"), value => { });

            using (WriteLease<Payload> first = owner.BorrowWrite())
            {
                Assert.Equal("alpha", first.Value.Name);
            }

            using WriteLease<Payload> second = owner.BorrowWrite();
            Assert.Equal("alpha", second.Value.Name);
        }

        /// <summary>
        /// Proves that two shared read leases may overlap and both read the projected value.
        /// </summary>
        [Fact]
        public void TwoReadLeases_Overlap_BothReadable()
        {
            using Owner<Payload> owner = Owner<Payload>.Create(() => new Payload("alpha"), value => { });
            using ReadLease<string> first = owner.BorrowRead(value => value.Name);
            using ReadLease<string> second = owner.BorrowRead(value => value.Name);

            Assert.True(first.IsActive);
            Assert.True(second.IsActive);
            Assert.Equal("alpha", first.Value);
            Assert.Equal("alpha", second.Value);
        }

        /// <summary>
        /// Proves that an ended read lease throws LeaseReleased even while another read lease stays open.
        /// </summary>
        [Fact]
        public void Value_AfterLeaseDisposeWithOtherLeaseOpen_ThrowsLeaseReleased()
        {
            using Owner<Payload> owner = Owner<Payload>.Create(() => new Payload("alpha"), value => { });
            using ReadLease<string> other = owner.BorrowRead(value => value.Name);
            ReadLease<string> lease = owner.BorrowRead(value => value.Name);
            lease.Dispose();

            OwnershipViolationException error = Assert.Throws<OwnershipViolationException>(() => lease.Value);

            Assert.Equal(OwnershipResult.LeaseReleased, error.Result);
            Assert.True(other.IsActive);
        }

        /// <summary>
        /// Proves that reading Value after the lease ended throws LeaseReleased.
        /// </summary>
        [Fact]
        public void Value_AfterLeaseDispose_ThrowsLeaseReleased()
        {
            using Owner<Payload> owner = Owner<Payload>.Create(() => new Payload("alpha"), value => { });
            ReadLease<string> lease = owner.BorrowRead(value => value.Name);
            lease.Dispose();

            OwnershipViolationException error = Assert.Throws<OwnershipViolationException>(() => lease.Value);

            Assert.Equal(OwnershipResult.LeaseReleased, error.Result);
        }

        private static string ReadAndReturn(Owner<Payload> owner)
        {
            using ReadLease<string> lease = owner.BorrowRead(value => value.Name);
            return lease.Value;
        }

        private sealed class Payload
        {
            public Payload(string name)
            {
                Name = name;
            }

            public string Name { get; }
        }
    }
}
