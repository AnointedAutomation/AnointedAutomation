// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Runtime.InteropServices;

namespace AnointedAutomation.Freestanding.Tests.CodeGen
{
    public static class ExecutableMemory
    {
        public static IntPtr Allocate(int size)
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                return VirtualAlloc(IntPtr.Zero, (UIntPtr)size, 0x3000, 0x40);
            }
            // Linux: mmap
            return mmap(IntPtr.Zero, (UIntPtr)size, 7, 0x22, -1, 0);
        }

        public static void Free(IntPtr ptr, int size)
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                VirtualFree(ptr, UIntPtr.Zero, 0x8000);
            }
            else
            {
                munmap(ptr, (UIntPtr)size);
            }
        }

        [DllImport("kernel32.dll")]
        private static extern IntPtr VirtualAlloc(IntPtr lpAddress, UIntPtr dwSize, uint flAllocationType, uint flProtect);

        [DllImport("kernel32.dll")]
        private static extern bool VirtualFree(IntPtr lpAddress, UIntPtr dwSize, uint dwFreeType);

        [DllImport("libc")]
        private static extern IntPtr mmap(IntPtr addr, UIntPtr length, int prot, int flags, int fd, long offset);

        [DllImport("libc")]
        private static extern int munmap(IntPtr addr, UIntPtr length);
    }
}
