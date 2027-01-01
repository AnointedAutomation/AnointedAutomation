// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Algorithms.Sets;
using Xunit;

namespace AnointedAutomation.Algorithms.Tests
{
    public class SetReconcileTests
    {
        [Fact]
        public void Reconcile_CaseInsensitiveComparer_Matches()
        {
            IReadOnlyList<string> expected = new List<string> { "A" };
            IReadOnlyList<string> actual = new List<string> { "a" };
            ReconcileResult<string> result = SetReconcile.Reconcile(expected, actual, StringComparer.OrdinalIgnoreCase);
            Assert.Equal(new List<string> { "A" }, result.Matched);
            Assert.Equal(1.0, result.Coverage, 9);
        }

        [Fact]
        public void Reconcile_DuplicatesCountedOnce()
        {
            IReadOnlyList<string> expected = new List<string> { "a", "a", "b" };
            IReadOnlyList<string> actual = new List<string> { "b" };
            ReconcileResult<string> result = SetReconcile.Reconcile(expected, actual, StringComparer.Ordinal);
            Assert.Equal(new List<string> { "a" }, result.Missing);
            Assert.Equal(new List<string>(), result.Extra);
            Assert.Equal(new List<string> { "b" }, result.Matched);
            Assert.Equal(0.5, result.Coverage, 9);
        }

        [Fact]
        public void Reconcile_EmptyExpected_FullyCovered()
        {
            IReadOnlyList<string> expected = new List<string>();
            IReadOnlyList<string> actual = new List<string> { "x" };
            ReconcileResult<string> result = SetReconcile.Reconcile(expected, actual, StringComparer.Ordinal);
            Assert.Equal(new List<string>(), result.Missing);
            Assert.Equal(new List<string> { "x" }, result.Extra);
            Assert.Equal(new List<string>(), result.Matched);
            Assert.Equal(1.0, result.Coverage, 9);
        }

        [Fact]
        public void Reconcile_MissingExtraMatched_Coverage()
        {
            IReadOnlyList<string> expected = new List<string> { "a", "b", "c" };
            IReadOnlyList<string> actual = new List<string> { "b", "c", "d" };
            ReconcileResult<string> result = SetReconcile.Reconcile(expected, actual, StringComparer.Ordinal);
            Assert.Equal(new List<string> { "a" }, result.Missing);
            Assert.Equal(new List<string> { "d" }, result.Extra);
            Assert.Equal(new List<string> { "b", "c" }, result.Matched);
            Assert.Equal(0.6666666667, result.Coverage, 9);
        }

        [Fact]
        public void Reconcile_NullActual_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => SetReconcile.Reconcile(new List<string>(), null!, StringComparer.Ordinal));
        }

        [Fact]
        public void Reconcile_NullComparer_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => SetReconcile.Reconcile(new List<string>(), new List<string>(), null!));
        }

        [Fact]
        public void Reconcile_NullExpected_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => SetReconcile.Reconcile<string>(null!, new List<string>(), StringComparer.Ordinal));
        }

        [Fact]
        public void Reconcile_SameKeysDifferentOrder_AllMatched()
        {
            IReadOnlyList<string> expected = new List<string> { "a", "b" };
            IReadOnlyList<string> actual = new List<string> { "b", "a" };
            ReconcileResult<string> result = SetReconcile.Reconcile(expected, actual, StringComparer.Ordinal);
            Assert.Equal(new List<string>(), result.Missing);
            Assert.Equal(new List<string>(), result.Extra);
            Assert.Equal(new List<string> { "a", "b" }, result.Matched);
            Assert.Equal(1.0, result.Coverage, 9);
        }
    }
}

// Jesus is King ✝️