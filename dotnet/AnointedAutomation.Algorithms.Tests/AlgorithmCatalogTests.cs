// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Xunit;

namespace AnointedAutomation.Algorithms.Tests
{
    /// <summary>
    /// Unit tests for the catalog and for the attribute it reads: the real catalog lists every algorithm by name, and a
    /// malformed algorithm is refused rather than published without a description or a runnable signature.
    /// </summary>
    public class AlgorithmCatalogTests
    {
        private const string WrapAdd = "wrap-add";

        /// <summary>
        /// Proves that an attribute with a blank text is refused, so a catalog entry never reaches a caller with an empty
        /// pattern, inputs, output or example.
        /// </summary>
        [Fact]
        public void Attribute_BlankText_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new AlgorithmAttribute(WrapAdd, " ", "value (long)", "long", "wrap-add 1 => 1"));
            Assert.Throws<ArgumentException>(
                () => new AlgorithmAttribute(string.Empty, "Wraps.", "value (long)", "long", "wrap-add 1 => 1"));
        }

        /// <summary>
        /// Proves that a name that is not kebab-case is refused where the attribute is written, so every name in the
        /// catalog can be typed on a command line as it is.
        /// </summary>
        [Fact]
        public void Attribute_InvalidName_Throws()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(
                () => new AlgorithmAttribute("Wrap_Add", "Adds.", "left (long)", "long", "Wrap_Add 1 => 1"));

            Assert.Contains("must be kebab-case", error.Message);
        }

        /// <summary>
        /// Proves that every algorithm ported from Stride is in the catalog under its kebab-case name with a
        /// plain-words pattern, so a person or a tool finds it by the pattern it solves.
        /// </summary>
        [Fact]
        public void Catalog_All_ContainsStridePorts()
        {
            string[] ports = new string[]
            {
                "lerp",
                "inverse-lerp",
                "smooth-step",
                "smoother-step",
                "exp-decay",
                "clamp",
                "snap",
                "is-in-range",
                "next-power-of-two",
                "previous-power-of-two",
                "align-up",
                "align-down",
                "is-aligned",
                "degrees-to-radians",
                "radians-to-degrees",
                "degrees-to-revolutions",
                "revolutions-to-degrees",
                "radians-to-revolutions",
                "revolutions-to-radians",
                "gradians-to-degrees",
                "gradians-to-radians",
                "radians-to-gradians",
                "revolutions-to-gradians",
                "gradians-to-revolutions",
                "srgb-to-linear",
                "linear-to-srgb"
            };

            foreach (string name in ports)
            {
                AlgorithmInfo? info;
                Assert.True(AlgorithmCatalog.TryFind(name, out info), "the catalog is missing '" + name + "'.");
                Assert.NotNull(info);
                Assert.False(string.IsNullOrWhiteSpace(info.Pattern));
                Assert.True(info.Method.IsStatic);
            }
        }
        /// <summary>
        /// Proves that the catalog reads every algorithm from the attribute on its method, in name order, so a caller
        /// finds them by the names the README shows.
        /// </summary>
        [Fact]
        public void Catalog_All_IsSortedByNameAndHoldsTheCircleAlgorithms()
        {
            Assert.Equal(43, AlgorithmCatalog.All.Count);
            for (int i = 1; i < AlgorithmCatalog.All.Count; i++)
            {
                Assert.True(
                    string.CompareOrdinal(AlgorithmCatalog.All[i - 1].Name, AlgorithmCatalog.All[i].Name) < 0,
                    "the catalog is not in name order at " + AlgorithmCatalog.All[i].Name);
            }

            AlgorithmInfo? add;
            Assert.True(AlgorithmCatalog.TryFind(WrapAdd, out add));
            Assert.NotNull(add);
            Assert.Equal(3, add.Parameters.Count);
            Assert.Equal("wrap-add 11 3 12 => 2", add.Example);

            AlgorithmInfo? distance;
            Assert.True(AlgorithmCatalog.TryFind("wrap-distance", out distance));
            Assert.NotNull(distance);

            AlgorithmInfo? between;
            Assert.True(AlgorithmCatalog.TryFind("business-days-between", out between));
            Assert.NotNull(between);
            Assert.Equal("business-days-between 2026-12-17 2026-12-21 => 2", between.Example);

            AlgorithmInfo? addBusinessDays;
            Assert.True(AlgorithmCatalog.TryFind("business-days-add", out addBusinessDays));
            Assert.NotNull(addBusinessDays);
            Assert.Equal("business-days-add 2026-12-17 1 => 2026-12-18", addBusinessDays.Example);
        }

        /// <summary>
        /// Proves that the catalog refuses two algorithms with the same name, because a caller could not say which one it
        /// wants.
        /// </summary>
        [Fact]
        public void Catalog_Build_DuplicateName_Throws()
        {
            InvalidOperationException error = Assert.Throws<InvalidOperationException>(
                () => AlgorithmCatalog.Build(new Type[] { typeof(DuplicateOne), typeof(DuplicateTwo) }));

            Assert.Contains("share the name 'sample-twice'", error.Message);
        }

        /// <summary>
        /// Proves that the catalog refuses an attributed method that is not public and static, because nothing could call
        /// it from the command line or from a consumer's code.
        /// </summary>
        [Fact]
        public void Catalog_Build_NonPublicStaticMethod_Throws()
        {
            InvalidOperationException error = Assert.Throws<InvalidOperationException>(
                () => AlgorithmCatalog.Build(new Type[] { typeof(HiddenMethod) }));

            Assert.Contains("must be a public static method", error.Message);
        }

        /// <summary>
        /// Proves that the catalog refuses a parameter type that cannot cross a command line, so a signature that no tool
        /// can fill is rejected where it is written.
        /// </summary>
        [Fact]
        public void Catalog_Build_UnsupportedParameterType_Throws()
        {
            InvalidOperationException error = Assert.Throws<InvalidOperationException>(
                () => AlgorithmCatalog.Build(new Type[] { typeof(DateParameter) }));

            Assert.Contains("takes a parameter of type DateTime", error.Message);
        }

        /// <summary>
        /// Proves that the catalog refuses a return type that cannot cross a command line, so a result no tool can print
        /// is rejected where it is written.
        /// </summary>
        [Fact]
        public void Catalog_Build_UnsupportedReturnType_Throws()
        {
            InvalidOperationException error = Assert.Throws<InvalidOperationException>(
                () => AlgorithmCatalog.Build(new Type[] { typeof(DateResult) }));

            Assert.Contains("returns DateTime", error.Message);
        }

        /// <summary>
        /// Proves the two periodic algorithms are in the catalog under their kebab-case names with the documented
        /// inputs and example, so the catalog offers the cadence math a caller or a tool can find and run.
        /// </summary>
        [Fact]
        public void Catalog_PeriodicAlgorithms_ArePresent()
        {
            AlgorithmInfo? index;
            Assert.True(AlgorithmCatalog.TryFind("period-index", out index));
            Assert.NotNull(index);
            Assert.Equal(3, index.Parameters.Count);
            Assert.Equal("period-index 25 0 10 => 2", index.Example);

            AlgorithmInfo? next;
            Assert.True(AlgorithmCatalog.TryFind("next-occurrence", out next));
            Assert.NotNull(next);
            Assert.Equal(3, next.Parameters.Count);
            Assert.Equal("next-occurrence 25 0 10 => 30", next.Example);
        }

        /// <summary>
        /// Proves that a name is looked up exactly, so a caller that types the wrong case is told the name is unknown.
        /// </summary>
        [Fact]
        public void Catalog_TryFind_IsCaseSensitive()
        {
            AlgorithmInfo? found;
            Assert.True(AlgorithmCatalog.TryFind(WrapAdd, out found));
            Assert.NotNull(found);

            AlgorithmInfo? missing;
            Assert.False(AlgorithmCatalog.TryFind("Wrap-Add", out missing));
            Assert.Null(missing);
        }

        /// <summary>
        /// Proves that an unknown name returns false with no algorithm, so a caller is told the name is missing instead
        /// of silently running a different algorithm.
        /// </summary>
        [Fact]
        public void Catalog_TryFind_Unknown_ReturnsFalse()
        {
            AlgorithmInfo? missing;
            Assert.False(AlgorithmCatalog.TryFind("wrap-subtract", out missing));
            Assert.Null(missing);
        }

        /// <summary>
        /// An algorithm with a parameter that cannot cross a command line.
        /// </summary>
        private static class DateParameter
        {
            /// <summary>Takes a date, which the tool cannot read.</summary>
            [Algorithm("sample-date", "Takes a date.", "moment (DateTime)", "long", "sample-date 2026-12-12 => 0")]
            public static long Days(DateTime moment)
            {
                return moment.Day;
            }
        }

        /// <summary>
        /// An algorithm with a result that cannot cross a command line.
        /// </summary>
        private static class DateResult
        {
            /// <summary>Returns a date, which the tool cannot print.</summary>
            [Algorithm("sample-today", "Returns a date.", "none", "DateTime", "sample-today => 2026-12-12")]
            public static DateTime Today()
            {
                return DateTime.UtcNow;
            }
        }

        /// <summary>
        /// The first of two algorithms that carry the same name, which the catalog must refuse.
        /// </summary>
        private static class DuplicateOne
        {
            /// <summary>The first method of the duplicate name.</summary>
            [Algorithm("sample-twice", "Says one.", "value (long)", "long", "sample-twice 1 => 1")]
            public static long One(long value)
            {
                return value;
            }
        }

        /// <summary>
        /// The second of two algorithms that carry the same name, which the catalog must refuse.
        /// </summary>
        private static class DuplicateTwo
        {
            /// <summary>The second method of the duplicate name.</summary>
            [Algorithm("sample-twice", "Says two.", "value (long)", "long", "sample-twice 1 => 2")]
            public static long Two(long value)
            {
                return value + 1;
            }
        }

        /// <summary>
        /// An algorithm written where no caller can reach it.
        /// </summary>
        private static class HiddenMethod
        {
            /// <summary>A private method that carries the attribute.</summary>
            [Algorithm("sample-hidden", "Hides.", "value (long)", "long", "sample-hidden 1 => 1")]
            internal static long Hidden(long value)
            {
                return value;
            }
        }
    }
}
