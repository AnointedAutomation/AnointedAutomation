// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

extern alias CodeFixes;

using System;
using System.Reflection;
using Microsoft.CodeAnalysis.CodeFixes;

namespace AnointedAutomation.Analyzers.Tests
{
    /// <summary>
    /// The shared scan of the code-fix assembly, so tests that assert a rule has (or has no) fix do not each carry
    /// their own copy of the reflection loop.
    /// </summary>
    internal static class CodeFixProviders
    {
        /// <summary>
        /// Reports whether any concrete code-fix provider in the code-fix assembly lists the diagnostic.
        /// </summary>
        /// <param name="id">The diagnostic id to look for.</param>
        /// <returns>True when a provider fixes the diagnostic; otherwise false.</returns>
        internal static bool HasProvider(string id)
        {
            Assembly assembly = typeof(CodeFixes::AnointedAutomation.Analyzers.CodeFixes.ExplicitTypeCodeFixProvider).Assembly;
            foreach (Type type in assembly.GetTypes())
            {
                if (type.IsAbstract || !typeof(CodeFixProvider).IsAssignableFrom(type))
                {
                    continue;
                }

                CodeFixProvider provider = (CodeFixProvider)Activator.CreateInstance(type)!;
                if (provider.FixableDiagnosticIds.Contains(id))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
