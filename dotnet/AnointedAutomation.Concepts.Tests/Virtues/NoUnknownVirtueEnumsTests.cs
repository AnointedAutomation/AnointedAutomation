// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using System;
using System.Linq;
using AnointedAutomation.Concepts;
using Xunit;

namespace AnointedAutomation.Concepts.Tests.Virtues
{
    /// <summary>
    /// Locks in the deliberate exceptions to the enum-zero convention (value 0 is normally Unknown or None).
    /// A virtue is never "unknown", so these enums have no Unknown, None or Default member:
    /// <list type="bullet">
    /// <item><description><see cref="VirtueId"/>: no member at 0; ids are the stable catalog numbers 1 to 59.</description></item>
    /// <item><description><see cref="VirtueCategory"/>: real categories only, numbered from 1.</description></item>
    /// </list>
    /// "No virtue" is expressed with a nullable (<c>VirtueId?</c>, <c>VirtueCategory?</c>), never a magic value.
    /// </summary>
    public class NoUnknownVirtueEnumsTests
    {
        private static readonly string[] ForbiddenNames = { "Unknown", "None", "Default", "Undefined", "NotSet", "Unspecified" };

        [Fact]
        public void VirtueId_HasNoUnknownOrNoneMember_AndNothingIsZero()
        {
            AssertNoPlaceholderMember(typeof(VirtueId));
            Assert.DoesNotContain(Enum.GetValues<VirtueId>(), id => (uint)id == 0u);
            Assert.False(Enum.IsDefined(default(VirtueId)));
        }

        [Fact]
        public void VirtueCategory_HasNoUnknownOrNoneMember_AndNothingIsZero()
        {
            AssertNoPlaceholderMember(typeof(VirtueCategory));
            Assert.DoesNotContain(Enum.GetValues<VirtueCategory>(), category => (uint)category == 0u);
            Assert.False(Enum.IsDefined(default(VirtueCategory)));
        }

        private static void AssertNoPlaceholderMember(Type enumType)
        {
            string[] names = Enum.GetNames(enumType);
            foreach (string forbidden in ForbiddenNames)
            {
                Assert.False(
                    names.Any(name => string.Equals(name, forbidden, StringComparison.OrdinalIgnoreCase)),
                    enumType.Name + " must not have a member named " + forbidden + ": a virtue is never unknown.");
            }
        }
    }
}
