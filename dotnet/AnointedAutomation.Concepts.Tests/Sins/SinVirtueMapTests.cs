// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System.Linq;
using AnointedAutomation.Concepts;
using Xunit;

namespace AnointedAutomation.Concepts.Tests.Sins
{
    public class SinVirtueMapTests
    {
        [Fact]
        public void EveryWitnessableSin_HasOpposingVirtuesFromTheCatalog()
        {
            foreach (SinEntry sin in SinCatalog.All.Where(e => !e.IsOmitted))
            {
                Assert.NotEmpty(sin.OpposingVirtues);
                Assert.All(sin.OpposingVirtues, virtue => Assert.Contains(virtue, VirtueCatalog.All));
                Assert.Equal(sin.OpposingVirtues.Count, sin.OpposingVirtues.Select(v => v.Id).Distinct().Count());
            }
        }

        [Fact]
        public void OmittedEntry_HasNoOpposingVirtues()
        {
            Assert.Empty(SinCatalog.Get(SinId.Omitted367).OpposingVirtues);
        }

        [Fact]
        public void CategoryDefault_IsUsedWhenNoCloserSetIsNamed()
        {
            Assert.Equal(
                new[] { VirtueId.TeachingTruth, VirtueId.Gentleness, VirtueId.Kindness },
                SinCatalog.Get(SinId.CursingTheRich).OpposingVirtues.Select(v => v.Id));
            Assert.Equal(
                new[] { VirtueId.Purity, VirtueId.SelfControl, VirtueId.Fidelity },
                SinCatalog.Get(SinId.Adultery).OpposingVirtues.Select(v => v.Id));
            Assert.Equal(
                new[] { VirtueId.ObedienceToGod, VirtueId.Trust, VirtueId.Worship },
                SinCatalog.Get(SinId.NotPrayingPrayerless).OpposingVirtues.Select(v => v.Id));
            Assert.Equal(
                new[] { VirtueId.Humility, VirtueId.Meekness },
                SinCatalog.Get(SinId.PrideProud).OpposingVirtues.Select(v => v.Id));
            Assert.Equal(
                new[] { VirtueId.SelfControl, VirtueId.Contentment, VirtueId.Diligence },
                SinCatalog.Get(SinId.GettingDrunkDrunken).OpposingVirtues.Select(v => v.Id));
            Assert.Equal(
                new[] { VirtueId.Trustworthiness, VirtueId.Integrity, VirtueId.JustRecompense },
                SinCatalog.Get(SinId.GivingAFalseReport).OpposingVirtues.Select(v => v.Id));
        }

        [Fact]
        public void CloserSet_OverridesTheCategoryDefault()
        {
            Assert.Equal(
                new[] { VirtueId.Love, VirtueId.Forgiveness, VirtueId.Peacemaking },
                SinCatalog.Get(SinId.Hate).OpposingVirtues.Select(v => v.Id));
            Assert.Equal(
                new[] { VirtueId.Contentment, VirtueId.Generosity },
                SinCatalog.Get(SinId.Envy).OpposingVirtues.Select(v => v.Id));
            Assert.Equal(
                new[] { VirtueId.Contentment, VirtueId.Diligence },
                SinCatalog.Get(SinId.Gambling).OpposingVirtues.Select(v => v.Id));
            Assert.Equal(
                new[] { VirtueId.Forgiveness, VirtueId.Compassion },
                SinCatalog.Get(SinId.NotForgivingOthers).OpposingVirtues.Select(v => v.Id));
            Assert.Equal(
                new[] { VirtueId.Hospitality, VirtueId.Generosity },
                SinCatalog.Get(SinId.NotBeingHospitable).OpposingVirtues.Select(v => v.Id));
            Assert.Equal(
                new[] { VirtueId.Integrity, VirtueId.TeachingTruth },
                SinCatalog.Get(SinId.Hypocritical).OpposingVirtues.Select(v => v.Id));
            Assert.Equal(
                new[] { VirtueId.Generosity, VirtueId.Integrity },
                SinCatalog.Get(SinId.Stealing).OpposingVirtues.Select(v => v.Id));
            Assert.Equal(
                new[] { VirtueId.Gentleness, VirtueId.Kindness },
                SinCatalog.Get(SinId.Cursing).OpposingVirtues.Select(v => v.Id));
            Assert.Equal(
                new[] { VirtueId.Kindness, VirtueId.TeachingTruth },
                SinCatalog.Get(SinId.Backbiting).OpposingVirtues.Select(v => v.Id));
        }
    }
}
