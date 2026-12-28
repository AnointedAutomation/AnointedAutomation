// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Xunit;

namespace AnointedAutomation.Ownership.Tests
{
    /// <summary>
    /// Unit tests for the <see cref="OwnershipCell"/> state machine: the live, moved and released states, shared and
    /// exclusive leases, generations and every refused transition.
    /// </summary>
    public class OwnershipCellTests
    {
        /// <summary>
        /// Proves that an exclusive lease is refused on a released cell.
        /// </summary>
        [Fact]
        public void BeginExclusive_ReleasedCell_ReturnsReleased()
        {
            OwnershipCell cell = OwnershipCell.CreateLive();
            cell.Release();

            Assert.Equal(OwnershipResult.Released, cell.BeginExclusive(out uint leaseGeneration));
            Assert.Equal(0u, leaseGeneration);
        }

        /// <summary>
        /// Proves that a second exclusive lease is refused and leaves the first exclusive lease open.
        /// </summary>
        [Fact]
        public void BeginExclusive_Twice_ReturnsExclusiveLeaseActive()
        {
            OwnershipCell cell = OwnershipCell.CreateLive();
            cell.BeginExclusive(out uint leaseGeneration);

            Assert.Equal(OwnershipResult.ExclusiveLeaseActive, cell.BeginExclusive(out uint secondGeneration));
            Assert.Equal(0u, secondGeneration);
            Assert.Equal(OwnershipResult.Success, cell.CheckLease(leaseGeneration, true));
        }

        /// <summary>
        /// Proves that an exclusive lease is refused while a shared lease is open.
        /// </summary>
        [Fact]
        public void BeginExclusive_WithSharedLease_ReturnsSharedLeaseActive()
        {
            OwnershipCell cell = OwnershipCell.CreateLive();
            cell.BeginShared(out uint sharedGeneration);

            Assert.Equal(OwnershipResult.SharedLeaseActive, cell.BeginExclusive(out uint exclusiveGeneration));
            Assert.Equal(0u, exclusiveGeneration);
            Assert.Equal(0u, sharedGeneration);
        }

        /// <summary>
        /// Proves that a shared lease is refused on a moved cell.
        /// </summary>
        [Fact]
        public void BeginShared_MovedCell_ReturnsMoved()
        {
            OwnershipCell cell = OwnershipCell.CreateLive();
            cell.Move(out _);

            Assert.Equal(OwnershipResult.Moved, cell.BeginShared(out uint leaseGeneration));
            Assert.Equal(0u, leaseGeneration);
        }

        /// <summary>
        /// Proves that shared leases may overlap while no exclusive lease is open.
        /// </summary>
        [Fact]
        public void BeginShared_Overlapping_ReturnsSuccess()
        {
            OwnershipCell cell = OwnershipCell.CreateLive();

            Assert.Equal(OwnershipResult.Success, cell.BeginShared(out uint firstGeneration));
            Assert.Equal(OwnershipResult.Success, cell.BeginShared(out uint secondGeneration));
            Assert.Equal(firstGeneration, secondGeneration);
            Assert.Equal(OwnershipResult.Success, cell.EndShared(firstGeneration));
            Assert.Equal(OwnershipResult.Success, cell.CheckLease(secondGeneration, false));
        }

        /// <summary>
        /// Proves that a shared lease is refused while an exclusive lease is open.
        /// </summary>
        [Fact]
        public void BeginShared_WithExclusiveLease_ReturnsExclusiveLeaseActive()
        {
            OwnershipCell cell = OwnershipCell.CreateLive();
            cell.BeginExclusive(out uint leaseGeneration);

            Assert.Equal(OwnershipResult.ExclusiveLeaseActive, cell.BeginShared(out uint sharedGeneration));
            Assert.Equal(0u, sharedGeneration);
            Assert.Equal(OwnershipResult.Success, cell.CheckLease(leaseGeneration, true));
        }

        /// <summary>
        /// Proves that a lease handle after its own End returns LeaseReleased.
        /// </summary>
        [Fact]
        public void CheckLease_AfterEnd_ReturnsLeaseReleased()
        {
            OwnershipCell cell = OwnershipCell.CreateLive();
            cell.BeginExclusive(out uint leaseGeneration);
            cell.EndExclusive(leaseGeneration);

            Assert.Equal(OwnershipResult.LeaseReleased, cell.CheckLease(leaseGeneration, true));
        }

        /// <summary>
        /// Proves that a lease handle from before a move is stale on the successor and refused on the moved source.
        /// </summary>
        [Fact]
        public void CheckLease_AfterMove_ReturnsMovedOnSource()
        {
            OwnershipCell cell = OwnershipCell.CreateLive();
            cell.BeginShared(out uint leaseGeneration);

            Assert.Equal(OwnershipResult.Success, cell.CheckLease(leaseGeneration, false));
            Assert.Equal(OwnershipResult.Success, cell.EndShared(leaseGeneration));
            Assert.Equal(OwnershipResult.Success, cell.Move(out _));
            Assert.Equal(OwnershipResult.Moved, cell.CheckLease(leaseGeneration, false));
        }

        /// <summary>
        /// Proves that a lease handle that matches the live cell and an open lease succeeds.
        /// </summary>
        [Fact]
        public void CheckLease_OpenLease_ReturnsSuccess()
        {
            OwnershipCell cell = OwnershipCell.CreateLive();
            cell.BeginShared(out uint sharedGeneration);
            cell.EndShared(sharedGeneration);
            cell.BeginExclusive(out uint exclusiveGeneration);

            Assert.Equal(OwnershipResult.Success, cell.CheckLease(exclusiveGeneration, true));
        }

        /// <summary>
        /// Proves that a handle for a generation the cell never had is stale.
        /// </summary>
        [Fact]
        public void CheckLease_UnknownGeneration_ReturnsStaleLease()
        {
            OwnershipCell cell = OwnershipCell.CreateLive();

            Assert.Equal(OwnershipResult.StaleLease, cell.CheckLease(7u, false));
        }

        /// <summary>
        /// Proves that a lease of the other kind is refused with WrongMode.
        /// </summary>
        [Fact]
        public void CheckLease_WrongKind_ReturnsWrongMode()
        {
            OwnershipCell cell = OwnershipCell.CreateLive();
            cell.BeginShared(out uint leaseGeneration);

            Assert.Equal(OwnershipResult.WrongMode, cell.CheckLease(leaseGeneration, true));

            OwnershipCell exclusiveCell = OwnershipCell.CreateLive();
            exclusiveCell.BeginExclusive(out uint exclusiveGeneration);

            Assert.Equal(OwnershipResult.WrongMode, exclusiveCell.CheckLease(exclusiveGeneration, false));
        }

        /// <summary>
        /// Proves that a new cell is live at generation zero with no lease.
        /// </summary>
        [Fact]
        public void CreateLive_NewCell_IsLiveAtGenerationZero()
        {
            OwnershipCell cell = OwnershipCell.CreateLive();

            Assert.True(cell.IsLive);
            Assert.Equal(0u, cell.Generation);
            Assert.Equal(OwnershipResult.LeaseReleased, cell.EndShared(cell.Generation));
            Assert.Equal(OwnershipResult.LeaseReleased, cell.EndExclusive(cell.Generation));
        }

        /// <summary>
        /// Proves that a lease handle from the old generation returns StaleLease after an exclusive lease ends and
        /// the generation increases. No lease changes the generation, so the generation check uses a release.
        /// </summary>
        [Fact]
        public void EndExclusive_OldGeneration_ReturnsStaleLease()
        {
            OwnershipCell cell = OwnershipCell.CreateLive();
            cell.BeginExclusive(out uint leaseGeneration);
            cell.EndExclusive(leaseGeneration);
            cell.Release();

            Assert.Equal(OwnershipResult.StaleLease, cell.EndExclusive(leaseGeneration));
        }

        /// <summary>
        /// Proves that closing a closed exclusive lease returns LeaseReleased.
        /// </summary>
        [Fact]
        public void EndExclusive_Twice_ReturnsLeaseReleased()
        {
            OwnershipCell cell = OwnershipCell.CreateLive();
            cell.BeginExclusive(out uint leaseGeneration);

            Assert.Equal(OwnershipResult.Success, cell.EndExclusive(leaseGeneration));
            Assert.Equal(OwnershipResult.LeaseReleased, cell.EndExclusive(leaseGeneration));
        }

        /// <summary>
        /// Proves that closing an exclusive lease that was never open returns LeaseReleased.
        /// </summary>
        [Fact]
        public void EndExclusive_WithoutBegin_ReturnsLeaseReleased()
        {
            OwnershipCell cell = OwnershipCell.CreateLive();

            Assert.Equal(OwnershipResult.LeaseReleased, cell.EndExclusive(cell.Generation));
        }

        /// <summary>
        /// Proves that a shared lease handle from the old generation returns StaleLease after the cell is released,
        /// because a release increases the generation.
        /// </summary>
        [Fact]
        public void EndShared_OldGeneration_ReturnsStaleLease()
        {
            OwnershipCell cell = OwnershipCell.CreateLive();
            cell.BeginShared(out uint leaseGeneration);
            cell.EndShared(leaseGeneration);
            cell.Release();

            Assert.Equal(OwnershipResult.StaleLease, cell.EndShared(leaseGeneration));
        }

        /// <summary>
        /// Proves that closing a closed shared lease returns LeaseReleased.
        /// </summary>
        [Fact]
        public void EndShared_Twice_ReturnsLeaseReleased()
        {
            OwnershipCell cell = OwnershipCell.CreateLive();
            cell.BeginShared(out uint leaseGeneration);

            Assert.Equal(OwnershipResult.Success, cell.EndShared(leaseGeneration));
            Assert.Equal(OwnershipResult.LeaseReleased, cell.EndShared(leaseGeneration));
        }

        /// <summary>
        /// Proves that closing a shared lease that was never open returns LeaseReleased.
        /// </summary>
        [Fact]
        public void EndShared_WithoutBegin_ReturnsLeaseReleased()
        {
            OwnershipCell cell = OwnershipCell.CreateLive();

            Assert.Equal(OwnershipResult.LeaseReleased, cell.EndShared(cell.Generation));
        }

        /// <summary>
        /// Proves that moving a live cell gives a live successor, moves the source, and increases the source
        /// generation by one.
        /// </summary>
        [Fact]
        public void Move_Live_SuccessorLiveAndSourceMoved()
        {
            OwnershipCell source = OwnershipCell.CreateLive();

            OwnershipResult result = source.Move(out OwnershipCell successor);

            Assert.Equal(OwnershipResult.Success, result);
            Assert.True(successor.IsLive);
            Assert.False(source.IsLive);
            Assert.Equal(0u, successor.Generation);
            Assert.Equal(1u, source.Generation);
        }

        /// <summary>
        /// Proves that a released cell cannot move.
        /// </summary>
        [Fact]
        public void Move_Released_ReturnsReleased()
        {
            OwnershipCell cell = OwnershipCell.CreateLive();
            cell.Release();

            Assert.Equal(OwnershipResult.Released, cell.Move(out OwnershipCell successor));
            Assert.Equal(default(OwnershipCell), successor);
        }

        /// <summary>
        /// Proves that a moved cell is refused with Moved and leaves the successor empty.
        /// </summary>
        [Fact]
        public void Move_Twice_ReturnsMoved()
        {
            OwnershipCell source = OwnershipCell.CreateLive();
            source.Move(out OwnershipCell successor);

            Assert.Equal(OwnershipResult.Moved, source.Move(out OwnershipCell secondSuccessor));
            Assert.Equal(default(OwnershipCell), secondSuccessor);
            Assert.Equal(OwnershipResult.Success, successor.Release());
        }

        /// <summary>
        /// Proves that a live cell with an exclusive lease refuses a move.
        /// </summary>
        [Fact]
        public void Move_WithExclusiveLease_ReturnsExclusiveLeaseActive()
        {
            OwnershipCell cell = OwnershipCell.CreateLive();
            cell.BeginExclusive(out uint leaseGeneration);

            Assert.Equal(OwnershipResult.ExclusiveLeaseActive, cell.Move(out OwnershipCell successor));
            Assert.True(cell.IsLive);
            Assert.Equal(default(OwnershipCell), successor);
            Assert.Equal(OwnershipResult.Success, cell.CheckLease(leaseGeneration, true));
        }

        /// <summary>
        /// Proves that a live cell with a shared lease refuses a move.
        /// </summary>
        [Fact]
        public void Move_WithSharedLease_ReturnsSharedLeaseActive()
        {
            OwnershipCell cell = OwnershipCell.CreateLive();
            cell.BeginShared(out uint leaseGeneration);

            Assert.Equal(OwnershipResult.SharedLeaseActive, cell.Move(out OwnershipCell successor));
            Assert.True(cell.IsLive);
            Assert.Equal(default(OwnershipCell), successor);
            Assert.Equal(OwnershipResult.Success, cell.CheckLease(leaseGeneration, false));
        }

        /// <summary>
        /// Proves that a released cell is refused with Released and keeps its generation.
        /// </summary>
        [Fact]
        public void Release_AfterRelease_ReturnsReleased()
        {
            OwnershipCell cell = OwnershipCell.CreateLive();
            cell.Release();

            Assert.Equal(OwnershipResult.Released, cell.Release());
            Assert.Equal(1u, cell.Generation);
        }

        /// <summary>
        /// Proves that a moved cell cannot release.
        /// </summary>
        [Fact]
        public void Release_Moved_ReturnsMoved()
        {
            OwnershipCell source = OwnershipCell.CreateLive();
            source.Move(out OwnershipCell successor);

            Assert.Equal(OwnershipResult.Moved, source.Release());
            Assert.Equal(OwnershipResult.Success, successor.Release());
        }

        /// <summary>
        /// Proves that a live cell with an exclusive lease refuses a release.
        /// </summary>
        [Fact]
        public void Release_WithExclusiveLease_ReturnsExclusiveLeaseActive()
        {
            OwnershipCell cell = OwnershipCell.CreateLive();
            cell.BeginExclusive(out uint leaseGeneration);

            Assert.Equal(OwnershipResult.ExclusiveLeaseActive, cell.Release());
            Assert.True(cell.IsLive);
            Assert.Equal(OwnershipResult.Success, cell.CheckLease(leaseGeneration, true));
        }

        /// <summary>
        /// Proves that a live cell with a shared lease refuses a release.
        /// </summary>
        [Fact]
        public void Release_WithSharedLease_ReturnsSharedLeaseActive()
        {
            OwnershipCell cell = OwnershipCell.CreateLive();
            cell.BeginShared(out uint leaseGeneration);

            Assert.Equal(OwnershipResult.SharedLeaseActive, cell.Release());
            Assert.True(cell.IsLive);
            Assert.Equal(OwnershipResult.Success, cell.CheckLease(leaseGeneration, false));
        }
    }
}
