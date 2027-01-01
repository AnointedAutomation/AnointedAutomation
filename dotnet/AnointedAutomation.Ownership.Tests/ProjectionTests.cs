// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Xunit;

namespace AnointedAutomation.Ownership.Tests
{
    /// <summary>
    /// Unit tests for the read projection shape check: unmanaged value types, strings and
    /// <see cref="ImmutableViewAttribute"/> types are allowed; mutable classes and structs with references are refused
    /// with WrongMode before any lease is taken.
    /// </summary>
    public class ProjectionTests
    {
        /// <summary>
        /// Proves that a projection to a class marked with ImmutableViewAttribute is allowed.
        /// </summary>
        [Fact]
        public void BorrowRead_ImmutableViewClass_Allowed()
        {
            using Owner<Payload> owner = Owner<Payload>.Create(() => new Payload("beta", 2), value => { });
            using ReadLease<PayloadView> lease = owner.BorrowRead(value => new PayloadView(value.Name));

            Assert.Equal("beta", lease.Value.Name);
        }

        /// <summary>
        /// Proves that a projection to a mutable class throws WrongMode with the type name and leaves no lease
        /// open, so an exclusive write lease then succeeds.
        /// </summary>
        [Fact]
        public void BorrowRead_MutableClass_ThrowsWrongMode_NoLeaseTaken()
        {
            using Owner<Payload> owner = Owner<Payload>.Create(() => new Payload("gamma", 3), value => { });

            OwnershipViolationException error = Assert.Throws<OwnershipViolationException>(
                () => owner.BorrowRead<Payload>(value => value));

            Assert.Equal(OwnershipResult.WrongMode, error.Result);
            Assert.Contains("Payload", error.Message, StringComparison.Ordinal);
            using WriteLease<Payload> write = owner.BorrowWrite();
            Assert.True(write.IsActive);
        }

        /// <summary>
        /// Proves that a projection to a string is allowed and returns the projected value.
        /// </summary>
        [Fact]
        public void BorrowRead_String_Allowed()
        {
            using Owner<Payload> owner = Owner<Payload>.Create(() => new Payload("alpha", 1), value => { });
            using ReadLease<string> lease = owner.BorrowRead(value => value.Name);

            Assert.Equal("alpha", lease.Value);
        }

        /// <summary>
        /// Proves that a struct with a reference field but no ImmutableViewAttribute throws WrongMode.
        /// </summary>
        [Fact]
        public void BorrowRead_StructWithReferenceField_ThrowsWrongMode()
        {
            using Owner<Payload> owner = Owner<Payload>.Create(() => new Payload("delta", 4), value => { });

            OwnershipViolationException error = Assert.Throws<OwnershipViolationException>(
                () => owner.BorrowRead(value => new ReferenceStruct { Name = value.Name }));

            Assert.Equal(OwnershipResult.WrongMode, error.Result);
        }

        /// <summary>
        /// Proves that a projection to an unmanaged value type is allowed and returns the projected value.
        /// </summary>
        [Fact]
        public void BorrowRead_UnmanagedStruct_Allowed()
        {
            using Owner<Payload> owner = Owner<Payload>.Create(() => new Payload("x", 7), value => { });
            using ReadLease<CountView> lease = owner.BorrowRead(value => new CountView { Count = value.Count });

            Assert.True(lease.IsActive);
            Assert.Equal(7, lease.Value.Count);
        }

        private struct CountView
        {
            public int Count;
        }

        private sealed class Payload
        {
            public Payload(string name, int count)
            {
                Count = count;
                Name = name;
            }

            public int Count { get; }

            public string Name { get; }
        }

        [ImmutableView]
        private sealed class PayloadView
        {
            public PayloadView(string name)
            {
                Name = name;
            }

            public string Name { get; }
        }

        private struct ReferenceStruct
        {
            public string Name;
        }
    }
}
