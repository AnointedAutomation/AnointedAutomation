// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Freestanding.CodeGen;
using Xunit;

namespace AnointedAutomation.Freestanding.Tests.CodeGen
{
    public class X64AssemblerTests
    {
        [Theory]
        [InlineData(new byte[] { 0x50 })]
        public void Encodings_MatchGoldenBytes(byte[] expected)
        {
            byte[] actual = X64Assembler.Push(Register.Rax);
            Assert.Equal(expected, actual);
        }
    }
}
