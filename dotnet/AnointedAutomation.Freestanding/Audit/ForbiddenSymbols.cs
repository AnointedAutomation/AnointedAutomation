// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Freestanding.Audit
{
    /// <summary>
    /// The forbidden symbol names and prefixes for a freestanding image.
    /// </summary>
    public static class ForbiddenSymbols
    {
        /// <summary>
        /// The exact forbidden symbol names.
        /// </summary>
        public static readonly string[] ExactNames = new string[]
        {
            "memcpy",
            "memset",
            "memmove",
            "memcmp",
            "strlen",
            "malloc",
            "calloc",
            "realloc",
            "free",
            "abort",
            "exit",
            "__stack_chk_fail",
            "__stack_chk_guard",
            "__udivti3",
            "__divti3",
            "__umodti3",
            "__modti3",
            "__muldi3",
            "__popcountdi2",
            "__tls_get_addr",
            "dlopen",
            "dlsym",
            "_start",
            "__libc_start_main",
        };

        /// <summary>
        /// The forbidden symbol name prefixes.
        /// </summary>
        public static readonly string[] Prefixes = new string[]
        {
            "_Unwind_",
            "__cxa_",
            "__gxx_",
            "Rhp",
            "S_P_CoreLib_",
            "RhNew",
            "coreclr_",
            "mono_",
            "GC_",
            "__asan_",
            "__ubsan_",
        };

        /// <summary>
        /// Determines whether a symbol name is forbidden.
        /// </summary>
        /// <param name="name">The symbol name.</param>
        /// <returns>True when the name is forbidden.</returns>
        /// <exception cref="ArgumentNullException">Thrown when name is null.</exception>
        public static bool IsForbidden(string name)
        {
            if (name == null)
            {
                throw new ArgumentNullException(nameof(name));
            }

            for (int i = 0; i < ExactNames.Length; i++)
            {
                if (string.Equals(name, ExactNames[i], StringComparison.Ordinal))
                {
                    return true;
                }
            }

            for (int i = 0; i < Prefixes.Length; i++)
            {
                if (name.StartsWith(Prefixes[i], StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
