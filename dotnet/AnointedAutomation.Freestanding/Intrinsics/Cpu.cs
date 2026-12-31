// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Freestanding.Intrinsics
{
    /// <summary>
    /// Hardware intrinsics for the freestanding subset. Bodies throw <see cref="PlatformNotSupportedException"/>
    /// on the host and are never validated or lowered.
    /// </summary>
    public static class Cpu
    {
        /// <summary>Halts the CPU.</summary>
        [Intrinsic]
        public static void Halt()
        {
            throw new PlatformNotSupportedException();
        }

        /// <summary>Disables interrupts.</summary>
        [Intrinsic]
        public static void DisableInterrupts()
        {
            throw new PlatformNotSupportedException();
        }

        /// <summary>Writes a byte to a port.</summary>
        /// <param name="port">The port.</param>
        /// <param name="value">The value.</param>
        [Intrinsic]
        public static void Out8(ushort port, byte value)
        {
            throw new PlatformNotSupportedException();
        }

        /// <summary>Reads a byte from a port.</summary>
        /// <param name="port">The port.</param>
        /// <returns>The value.</returns>
        [Intrinsic]
        public static byte In8(ushort port)
        {
            throw new PlatformNotSupportedException();
        }

        /// <summary>Writes a 32-bit value to a port.</summary>
        /// <param name="port">The port.</param>
        /// <param name="value">The value.</param>
        [Intrinsic]
        public static void Out32(ushort port, uint value)
        {
            throw new PlatformNotSupportedException();
        }
    }
}
