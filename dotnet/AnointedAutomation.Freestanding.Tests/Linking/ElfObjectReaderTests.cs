// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Immutable;
using AnointedAutomation.Freestanding.Linking;
using Xunit;

namespace AnointedAutomation.Freestanding.Tests.Linking
{
    /// <summary>
    /// Proves the ELF object reader rejects unsupported relocation types.
    /// </summary>
    public class ElfObjectReaderTests
    {
        /// <summary>
        /// Assumption: an unsupported relocation type is rejected with AA2104. Grounded: only R_X86_64_PC32/PLT32/64 are allowed. Bounded: relocation type field. Would be wrong if unknown relocations were silently ignored.
        /// </summary>
        [Fact]
        public void UnsupportedRelocation_AA2104()
        {
            byte[] obj = ElfObjectWriter.CreateObject(".text", new byte[] { 0x90, 0x90, 0x90, 0x90 }, new string[] { "sym" }, new ulong[] { 0 }, new ushort[] { 1 }, new uint[] { 0 }, new uint[] { 2 }, new uint[] { 999 }, new long[] { 0 });
            FreestandingObject input = new FreestandingObject("bad.o", obj, ImmutableArray.Create("sym"));

            LinkerException ex = Assert.Throws<LinkerException>(() => ElfObjectReader.Read(input));
            Assert.Equal(LinkDiagnosticIds.UnsupportedObject, ex.Diagnostic.Id);
        }
    }
}
