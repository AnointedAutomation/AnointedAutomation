// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Ownership
{
    /// <summary>
    /// Marks a struct or class that carries a linear ownership contract: a value that must be used once and moved or
    /// released, never copied and abandoned.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, AllowMultiple = false, Inherited = false)]
    public sealed class LinearAttribute : Attribute
    {
    }
}
