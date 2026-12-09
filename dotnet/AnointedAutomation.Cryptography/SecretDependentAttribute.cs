// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Cryptography
{
    /// <summary>
    /// Marks a method whose control flow must not depend on secret data. The constant-time structure test reads this
    /// attribute from the compiled assembly and inspects the method's IL for conditional branches.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = false)]
    internal sealed class SecretDependentAttribute : Attribute
    {
    }
}
