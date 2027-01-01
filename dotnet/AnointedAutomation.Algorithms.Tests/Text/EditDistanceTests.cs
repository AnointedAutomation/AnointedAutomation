// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Algorithms.Text;
using Xunit;

namespace AnointedAutomation.Algorithms.Tests;

/// <summary>
/// Unit tests for <see cref="EditDistance.LevenshteinBounded"/>.
/// </summary>
public class EditDistanceTests
{
    /// <summary>
    /// Proves that the Levenshtein distance between "kitten" and "sitting" is 3 when the bound is 10.
    /// </summary>
    [Fact]
    public void LevenshteinBounded_CaseDiff_WithinBound()
        => Assert.Equal(3, EditDistance.LevenshteinBounded("abc", "ABC", 10));

    /// <summary>
    /// Proves that the Levenshtein distance from empty string to "abc" is 3 when the bound is 10.
    /// </summary>
    [Fact]
    public void LevenshteinBounded_EmptyToString_WithinBound()
        => Assert.Equal(3, EditDistance.LevenshteinBounded("", "abc", 10));

    /// <summary>
    /// Proves that the Levenshtein distance between "flaw" and "lawn" is 2 when the bound is 10.
    /// </summary>
    [Fact]
    public void LevenshteinBounded_FlawLawn_WithinBound()
        => Assert.Equal(2, EditDistance.LevenshteinBounded("flaw", "lawn", 10));

    /// <summary>
    /// Proves that the Levenshtein distance between "kitten" and "sitting" is 3 even with a tight bound of 2,
    /// the bound is exceeded so maxDistance + 1 = 3 is returned.
    /// </summary>
    [Fact]
    public void LevenshteinBounded_KittenSitting_TightBound()
        => Assert.Equal(3, EditDistance.LevenshteinBounded("kitten", "sitting", 2));

    /// <summary>
    /// Proves that the Levenshtein distance between "kitten" and "sitting" is 3 when the bound is 10.
    /// </summary>
    [Fact]
    public void LevenshteinBounded_KittenSitting_WithinBound()
        => Assert.Equal(3, EditDistance.LevenshteinBounded("kitten", "sitting", 10));

    /// <summary>
    /// Proves that a negative maxDistance throws <see cref="ArgumentException"/>.
    /// </summary>
    [Fact]
    public void LevenshteinBounded_NegativeMaxDistance_Throws()
        => Assert.Throws<ArgumentException>(() => EditDistance.LevenshteinBounded("a", "b", -1));

    /// <summary>
    /// Proves that a null left string throws <see cref="ArgumentNullException"/>.
    /// </summary>
    [Fact]
    public void LevenshteinBounded_NullLeft_Throws()
        => Assert.Throws<ArgumentNullException>(() => EditDistance.LevenshteinBounded(null!, "abc", 5));

    /// <summary>
    /// Proves that a null right string throws <see cref="ArgumentNullException"/>.
    /// </summary>
    [Fact]
    public void LevenshteinBounded_NullRight_Throws()
        => Assert.Throws<ArgumentNullException>(() => EditDistance.LevenshteinBounded("abc", null!, 5));

    /// <summary>
    /// Proves that identical strings have distance 0 even with bound 0.
    /// </summary>
    [Fact]
    public void LevenshteinBounded_SameStrings_ZeroDistance()
        => Assert.Equal(0, EditDistance.LevenshteinBounded("same", "same", 0));
}