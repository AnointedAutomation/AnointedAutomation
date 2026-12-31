// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Xunit;

namespace AnointedAutomation.Ownership.Tests
{
    /// <summary>
    /// Unit tests for the hosted <see cref="Owner{T}"/>: exclusive creation, adoption, move, exactly-once release and
    /// the validation of invalid input.
    /// </summary>
    public class OwnerTests
    {
        /// <summary>
        /// Proves that a null existing object in Adopt throws ArgumentNullException naming the parameter.
        /// </summary>
        [Fact]
        public void Adopt_NullExisting_Throws()
        {
            ArgumentNullException error = Assert.Throws<ArgumentNullException>(
                () => Owner<object>.Adopt(null!, value => { }));

            Assert.Equal("existing", error.ParamName);
        }

        /// <summary>
        /// Proves that a null release action in Adopt throws ArgumentNullException naming the parameter.
        /// </summary>
        [Fact]
        public void Adopt_NullRelease_Throws()
        {
            ArgumentNullException error = Assert.Throws<ArgumentNullException>(
                () => Owner<object>.Adopt(new object(), null!));

            Assert.Equal("release", error.ParamName);
        }

        /// <summary>
        /// Proves that adopting an existing object sets IsAdopted and keeps the payload.
        /// </summary>
        [Fact]
        public void Adopt_SetsIsAdopted()
        {
            object payload = new object();
            int releases = 0;

            using (Owner<object> owner = Owner<object>.Adopt(payload, value => releases++))
            {
                Assert.True(owner.IsAdopted);
                Assert.True(owner.IsLive);
                Assert.Same(payload, owner.Value);
            }

            Assert.Equal(1, releases);
        }

        /// <summary>
        /// Proves that a factory that returns null throws ArgumentException naming the factory.
        /// </summary>
        [Fact]
        public void Create_FactoryReturnsNull_Throws()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(
                () => Owner<object>.Create(() => null!, value => { }));

            Assert.Equal("factory", error.ParamName);
        }

        /// <summary>
        /// Proves that a factory that throws propagates its exception and release never runs.
        /// </summary>
        [Fact]
        public void Create_FactoryThrows_PropagatesException()
        {
            int releases = 0;

            Assert.Throws<InvalidOperationException>(
                () => Owner<object>.Create(() => throw new InvalidOperationException("factory failed"), value => releases++));
            Assert.Equal(0, releases);
        }

        /// <summary>
        /// Proves that Create sets IsAdopted to false and owns the created payload.
        /// </summary>
        [Fact]
        public void Create_NewObject_IsNotAdopted()
        {
            using Owner<object> owner = Owner<object>.Create(() => new object(), value => { });

            Assert.False(owner.IsAdopted);
            Assert.True(owner.IsLive);
            Assert.NotNull(owner.Value);
        }

        /// <summary>
        /// Proves that a null factory throws ArgumentNullException naming the parameter.
        /// </summary>
        [Fact]
        public void Create_NullFactory_Throws()
        {
            ArgumentNullException error = Assert.Throws<ArgumentNullException>(
                () => Owner<object>.Create(null!, value => { }));

            Assert.Equal("factory", error.ParamName);
        }

        /// <summary>
        /// Proves that a null release action in Create throws ArgumentNullException naming the parameter.
        /// </summary>
        [Fact]
        public void Create_NullRelease_Throws()
        {
            ArgumentNullException error = Assert.Throws<ArgumentNullException>(
                () => Owner<object>.Create(() => new object(), null!));

            Assert.Equal("release", error.ParamName);
        }

        /// <summary>
        /// Proves that disposing the successor after a move runs release once and that the source then refuses
        /// both Dispose and Move with Moved.
        /// </summary>
        [Fact]
        public void Dispose_AfterMove_ReleaseRunsOnceFromSuccessor()
        {
            int releases = 0;
            Owner<object> source = Owner<object>.Create(() => new object(), value => releases++);
            Owner<object> successor = source.Move();

            successor.Dispose();

            Assert.Equal(1, releases);
            OwnedValueThrowsMoved(source);
            OwnershipViolationException moveError = Assert.Throws<OwnershipViolationException>(() => source.Move());
            Assert.Equal(OwnershipResult.Moved, moveError.Result);
            Assert.Equal(1, releases);
        }

        /// <summary>
        /// Proves that the release action runs outside the owner lock, so it can call back into the owner without a
        /// deadlock and sees IsLive false.
        /// </summary>
        [Fact]
        public void Dispose_ReleaseCallsBackIntoOwner_RunsOutsideLock()
        {
            Owner<object>? owner = null;
            bool liveDuringRelease = true;
            owner = Owner<object>.Create(() => new object(), value => liveDuringRelease = owner!.IsLive);

            owner.Dispose();

            Assert.False(liveDuringRelease);
        }

        /// <summary>
        /// Proves that a second Dispose throws OwnershipViolationException(Released) and that release ran once.
        /// </summary>
        [Fact]
        public void Dispose_Twice_ThrowsReleased_ReleaseCountOne()
        {
            int releases = 0;
            Owner<object> owner = Owner<object>.Create(() => new object(), value => releases++);

            owner.Dispose();
            OwnershipViolationException error = Assert.Throws<OwnershipViolationException>(() => owner.Dispose());

            Assert.Equal(OwnershipResult.Released, error.Result);
            Assert.Equal(1, releases);
            Assert.False(owner.IsLive);
        }

        /// <summary>
        /// Proves that moving an adopted owner keeps IsAdopted on the successor.
        /// </summary>
        [Fact]
        public void Move_AdoptedOwner_SuccessorKeepsIsAdopted()
        {
            Owner<object> owner = Owner<object>.Adopt(new object(), value => { });
            Owner<object> successor = owner.Move();

            Assert.True(successor.IsAdopted);
        }

        /// <summary>
        /// Proves that every copy of one owner reference is invalid after a move and only the successor returns the
        /// payload.
        /// </summary>
        [Fact]
        public void Move_AllCopiesInvalid_SuccessorValid()
        {
            object payload = new object();
            Owner<object> owner = Owner<object>.Create(() => payload, value => { });
            Owner<object> copy = owner;

            Owner<object> successor = owner.Move();

            Assert.False(owner.IsLive);
            Assert.False(copy.IsLive);
            OwnedValueThrowsMoved(owner);
            OwnedValueThrowsMoved(copy);
            Assert.Same(payload, successor.Value);
            Assert.True(successor.IsLive);
        }

        /// <summary>
        /// Proves that moving a released owner throws OwnershipViolationException(Released).
        /// </summary>
        [Fact]
        public void Move_ReleasedOwner_ThrowsReleased()
        {
            Owner<object> owner = Owner<object>.Create(() => new object(), value => { });
            owner.Dispose();

            OwnershipViolationException error = Assert.Throws<OwnershipViolationException>(() => owner.Move());

            Assert.Equal(OwnershipResult.Released, error.Result);
        }

        /// <summary>
        /// Proves that moving a moved owner throws OwnershipViolationException(Moved).
        /// </summary>
        [Fact]
        public void Move_Twice_ThrowsMoved()
        {
            Owner<object> owner = Owner<object>.Create(() => new object(), value => { });
            owner.Move();

            OwnershipViolationException error = Assert.Throws<OwnershipViolationException>(() => owner.Move());

            Assert.Equal(OwnershipResult.Moved, error.Result);
        }

        /// <summary>
        /// Proves that Value throws OwnershipViolationException(Released) on a released owner.
        /// </summary>
        [Fact]
        public void Value_ReleasedOwner_ThrowsReleased()
        {
            Owner<object> owner = Owner<object>.Create(() => new object(), value => { });
            owner.Dispose();

            OwnershipViolationException error = Assert.Throws<OwnershipViolationException>(() => owner.Value);

            Assert.Equal(OwnershipResult.Released, error.Result);
        }

        /// <summary>Asserts that reading the value of an owner reports that it has moved.</summary>
        /// <param name="owner">The owner that should have been moved from.</param>
        private static void OwnedValueThrowsMoved(Owner<object> owner)
        {
            OwnershipViolationException error = Assert.Throws<OwnershipViolationException>(() => owner.Value);
            Assert.Equal(OwnershipResult.Moved, error.Result);
        }
    }
}
