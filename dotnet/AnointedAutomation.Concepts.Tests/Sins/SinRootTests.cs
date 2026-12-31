// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Xunit;
using AnointedAutomation.Concepts;
using AnointedAutomation.Enums;

namespace AnointedAutomation.Concepts.Tests.Sins
{
    /// <summary>
    /// Proves the root-sin hierarchy: the SinRoot enum starts at 1 without a 0 member, SinConcept has
    /// only Pride as a direct child, Pride has exactly the seventeen abstract sin roots, leaves keep
    /// the old names, gravity, Scripture, facets and JSON, and the Rahab exception stays on Lying.
    /// </summary>
    public class SinRootTests
    {
        private static readonly string[] RootOrder =
        {
            "Pride", "Deceit", "Unbelief", "Hatred", "Rebellion", "Idolatry", "Lust", "Injustice",
            "Greed", "Irreverence", "Folly", "Cowardice", "Wrath", "Sloth", "Strife", "Envy",
            "Ingratitude", "Gluttony"
        };

        [Fact]
        public void AlsoRootedIn_IsSetOnlyForGreedLustAndUnbelief()
        {
            Assert.Equal(new[] { "1 Timothy 6:10" }, new LoveOfMoney().AlsoRootedIn.Select(r => r.ToString()).ToArray());
            Assert.Equal(new[] { "James 1:15" }, new LustfulDesire().AlsoRootedIn.Select(r => r.ToString()).ToArray());
            Assert.Equal(new[] { "Romans 14:23" }, new HardnessOfHeart().AlsoRootedIn.Select(r => r.ToString()).ToArray());
            Assert.Empty(new SelfExaltation().AlsoRootedIn);
            Assert.Empty(new Lying().AlsoRootedIn);
        }

        [Fact]
        public void ExistingRootLeaves_KeepOldNameValuesAndJson()
        {
            (MoralConcept Leaf, string Json)[] cases =
            {
                (new SelfExaltation(), "{\"Name\":\"Pride\",\"Scripture\":\"Proverbs 16:18\",\"Gravity\":2,\"Restoration\":0}"),
                (new Lying(), "{\"Name\":\"Deceit\",\"Scripture\":\"Proverbs 12:22\",\"Gravity\":2,\"Restoration\":0}"),
                (new HatredOfBrother(), "{\"Name\":\"Hatred\",\"Scripture\":\"Galatians 5:20\",\"Gravity\":3,\"Restoration\":0}"),
                (new Defiance(), "{\"Name\":\"Rebellion\",\"Scripture\":\"1 Samuel 15:23\",\"Gravity\":3,\"Restoration\":0}"),
                (new FalseWorship(), "{\"Name\":\"Idolatry\",\"Scripture\":\"Exodus 20:3\",\"Gravity\":3,\"Restoration\":0}"),
                (new LustfulDesire(), "{\"Name\":\"Lust\",\"Scripture\":\"Matthew 5:28\",\"Gravity\":2,\"Restoration\":0}"),
                (new LoveOfMoney(), "{\"Name\":\"Greed\",\"Scripture\":\"1 Timothy 6:10\",\"Gravity\":2,\"Restoration\":0}"),
                (new Laziness(), "{\"Name\":\"Sloth\",\"Scripture\":\"Proverbs 6:10-11\",\"Gravity\":1,\"Restoration\":0}"),
                (new EnvyOfNeighbor(), "{\"Name\":\"Envy\",\"Scripture\":\"1 Corinthians 13:4\",\"Gravity\":1,\"Restoration\":0}"),
                (new Thanklessness(), "{\"Name\":\"Ingratitude\",\"Scripture\":\"2 Timothy 3:2\",\"Gravity\":1,\"Restoration\":0}"),
                (new Overindulgence(), "{\"Name\":\"Gluttony\",\"Scripture\":\"Proverbs 23:21\",\"Gravity\":1,\"Restoration\":0}")
            };
            foreach ((MoralConcept leaf, string expected) in cases)
            {
                Assert.Equal(expected, JsonSerializer.Serialize(leaf, leaf.GetType()));
            }
        }

        [Fact]
        public void Lying_KeepsRahabExceptionAndOtherDeceitChildrenDoNotInheritIt()
        {
            Act protect = new Act("hid the spies", new Lying()).InContext(new Circumstance("protectingInnocentLife"));
            Assert.False(new Lying().Violates(new Faithfulness(), protect));
            Assert.True(new FalseWitness().Violates(new Faithfulness(), protect));
            Assert.True(new Slander().Violates(new Faithfulness(), protect));
        }

        [Fact]
        public void NewRootLeaves_OverrideNameAndScriptureAndInheritGravityAndFacets()
        {
            Assert.Equal("HardnessOfHeart", new HardnessOfHeart().Name);
            Assert.Equal("Hebrews 3:15", new HardnessOfHeart().Scripture);
            Assert.Equal("Apostasy", new Apostasy().Name);
            Assert.Equal("Hebrews 6:6", new Apostasy().Scripture);
            Assert.Equal("RejectingCorrection", new RejectingCorrection().Name);
            Assert.Equal("Proverbs 12:1", new RejectingCorrection().Scripture);
            Assert.Equal("FearOfMan", new FearOfMan().Name);
            Assert.Equal("Proverbs 29:25", new FearOfMan().Scripture);
            Assert.Equal(Gravity.Grave, new HardnessOfHeart().Gravity);
            Assert.True(new FearOfMan().Violates(new Faithfulness()));
        }

        [Fact]
        public void PrideWitness_IsNullOnlyForLustAndCowardice()
        {
            (string Root, Pride Sin, string? Witness)[] cases =
            {
                ("Deceit", new Lying(), "Psalms 119:69"),
                ("Unbelief", new HardnessOfHeart(), "Psalms 10:4"),
                ("Hatred", new HatredOfBrother(), "Psalms 73:6"),
                ("Rebellion", new Defiance(), "Nehemiah 9:16"),
                ("Idolatry", new FalseWorship(), "Romans 1:22-23"),
                ("Lust", new LustfulDesire(), null),
                ("Injustice", new InjusticeProbe(), "Psalms 10:2"),
                ("Greed", new LoveOfMoney(), "Habakkuk 2:5"),
                ("Irreverence", new IrreverenceProbe(), "Isaiah 37:23"),
                ("Folly", new RejectingCorrection(), "Romans 1:22"),
                ("Cowardice", new FearOfMan(), null),
                ("Wrath", new WrathProbe(), "Proverbs 21:24"),
                ("Sloth", new Laziness(), "Proverbs 26:16"),
                ("Strife", new StrifeProbe(), "Proverbs 13:10"),
                ("Envy", new EnvyOfNeighbor(), "1 Timothy 6:4"),
                ("Ingratitude", new Thanklessness(), "2 Chronicles 32:25"),
                ("Gluttony", new Overindulgence(), "Ezekiel 16:49")
            };
            Assert.Equal(17, cases.Length);
            foreach ((string root, Pride sin, string? expected) in cases)
            {
                string? actual = sin.PrideWitness.HasValue ? sin.PrideWitness.Value.ToString() : null;
                Assert.True(string.Equals(expected, actual, StringComparison.Ordinal), root + " PrideWitness was " + actual + ", expected " + expected + ".");
            }
        }

        [Fact]
        public void SinConcept_HasOnlyPrideDirectlyAndPrideHasSeventeenAbstractRoots()
        {
            Type sinConcept = typeof(SinConcept);
            Type[] direct = sinConcept.Assembly.GetTypes().Where(t => t.BaseType == sinConcept).ToArray();
            Assert.Single(direct);
            Assert.Equal(typeof(Pride), direct[0]);

            string[] children = sinConcept.Assembly.GetTypes()
                .Where(t => t.BaseType == typeof(Pride) && t.IsAbstract)
                .Select(t => t.Name)
                .OrderBy(n => n, StringComparer.Ordinal)
                .ToArray();
            string[] expected = RootOrder.Where(n => !string.Equals(n, "Pride", StringComparison.Ordinal))
                .OrderBy(n => n, StringComparer.Ordinal)
                .ToArray();
            Assert.Equal(expected, children);
        }

        [Fact]
        public void SinRoot_StartsAtOneInTheGivenOrderWithNoZeroMember()
        {
            SinRoot[] values = Enum.GetValues<SinRoot>();
            Assert.Equal(RootOrder.Length, values.Length);
            Assert.DoesNotContain(0, values.Select(v => (int)v));
            for (int i = 0; i < RootOrder.Length; i++)
            {
                Assert.Equal(i + 1, (int)values[i]);
                Assert.Equal(RootOrder[i], values[i].ToString());
            }
        }

        private sealed class InjusticeProbe : Injustice
        {
        }

        private sealed class IrreverenceProbe : Irreverence
        {
        }

        private sealed class StrifeProbe : Strife
        {
        }

        private sealed class WrathProbe : Wrath
        {
        }
    }
}
