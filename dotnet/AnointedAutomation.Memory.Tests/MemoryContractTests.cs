// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Reflection;
using Xunit;

namespace AnointedAutomation.Memory.Tests
{
    public class MemoryContractTests
    {
        [Fact]
        public void AssemblyRetiresForcedCollection()
        {
            Assembly memory = Assembly.Load("AnointedAutomation.Memory");
            Assert.Null(memory.GetType("AnointedAutomation.Optimization.Memory.GarbageCollection"));
        }
    }
}
