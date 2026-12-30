// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/Helpers/DiagnosticExtensions.cs, Copyright (c) NUnit, licensed under MIT. Modified by Anointed Automation: adapted to repository style.

using System;
using System.Reflection;
using Microsoft.CodeAnalysis;

namespace AnointedAutomation.Analyzers.NUnit.Helpers
{
    internal static class DiagnosticExtensions
    {
        private static readonly PropertyInfo? argumentsProperty = typeof(Diagnostic).GetProperty("Arguments", BindingFlags.Instance | BindingFlags.NonPublic);

        public static object[] Arguments(this Diagnostic diagnostic)
        {
            if (argumentsProperty == null)
            {
                return Array.Empty<object>();
            }

            object? value = argumentsProperty.GetValue(diagnostic);
            return value as object[] ?? Array.Empty<object>();
        }
    }
}
